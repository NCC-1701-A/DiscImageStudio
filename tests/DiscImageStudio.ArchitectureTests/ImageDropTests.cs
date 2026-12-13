using System.IO;
using System.Reflection;
using System.Text.Json.Nodes;
using DiscImageStudio.Core;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DiscImageStudio.ViewModels;
using DiscImageStudio.Views;

internal static class ImageDropTests
{
    internal static void Run()
    {
        WpfTestHost.Run(CheckDrop);
        Console.WriteLine("image-drop: multiple files, filtering, fitting, failure feedback, vanished files and busy guard passed");
    }

    private static void CheckDrop()
    {
        string root = Path.Combine(Path.GetTempPath(), $"image-drop-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        ShellViewModel shell = new(Dispatcher.CurrentDispatcher);
        DesignView view = new(shell.Design);
        try
        {
            string first = Path.Combine(root, "first.PNG");
            string second = Path.Combine(root, "second.png");
            PngBitmapEncoder encoder = new();
            encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(
                4, 2, 96, 96, PixelFormats.Bgra32, null,
                Enumerable.Repeat((byte)255, 32).ToArray(), 16)));
            using (FileStream output = File.Create(first)) encoder.Save(output);
            File.Copy(first, second);
            string text = Path.Combine(root, "notes.txt");
            File.WriteAllText(text, "not artwork");
            string corrupt = Path.Combine(root, "broken.png");
            File.WriteAllText(corrupt, "not an image");

            DataObject files = new(DataFormats.FileDrop, new[] { first, text, root, second, corrupt });
            DragEventArgs hover = Raise(view, files, DragDrop.PreviewDragEnterEvent);
            Require(hover.Handled && hover.Effects == DragDropEffects.Copy, "image hover offers copy");
            Require(shell.Design.Layers.Count == 0, "hover does not import");
            // Route from a child text field to ensure the page handles it before text editing.
            TextBox child = new();
            view.Content = child;
            DragEventArgs drop = Raise(child, files, DragDrop.PreviewDropEvent);
            Require(drop.Handled && drop.Effects == DragDropEffects.Copy, "child drop reaches page");
            Wait(shell.Design.ActiveImportTask);
            Require(shell.Design.Layers.Select(layer => layer.ImagePath).SequenceEqual([second, first]),
                "only decoded images become layers, in the picker's stacking order");
            Require(shell.Design.SelectedLayer?.ImagePath == first, "first imported image is selected");
            Require(shell.Design.Layers.All(layer => layer.Image is not null
                && layer.BaseWidthMm > 0 && layer.BaseWidthMm == 2 * layer.BaseHeightMm),
                "images keep their aspect ratio and physical fit");
            Require(shell.Toasts.Count == 1 && shell.Toasts[0].Message.Contains(corrupt),
                "corrupt image is reported without losing valid images");

            DesignView snapshot = new(shell.Design);
            Size size = new(1440, 1000);
            snapshot.Measure(size);
            snapshot.Arrange(new Rect(size));
            snapshot.UpdateLayout();
            UiLayoutSnapshot.Save(snapshot, "design-image-drop");

            Require(Raise(view, new DataObject(DataFormats.FileDrop, new[] { text, root }),
                DragDrop.PreviewDragOverEvent).Effects == DragDropEffects.None, "unrelated files rejected");
            DragEventArgs textDrop = Raise(view, new DataObject(DataFormats.Text, first),
                DragDrop.PreviewDropEvent);
            Require(textDrop.Handled && textDrop.Effects == DragDropEffects.None,
                "text is not a file drop");
            Require(Raise(view, files, DragDrop.PreviewDropEvent, DragDropEffects.Move).Effects
                == DragDropEffects.None, "move-only source is rejected");

            string vanished = Path.Combine(root, "vanished.png");
            File.Copy(first, vanished);
            DataObject vanishing = new(DataFormats.FileDrop, new[] { vanished });
            Require(Raise(view, vanishing, DragDrop.PreviewDragOverEvent).Effects
                == DragDropEffects.Copy, "hover accepts an image before it disappears");
            File.Delete(vanished);
            Require(Raise(view, vanishing, DragDrop.PreviewDropEvent).Effects
                == DragDropEffects.None, "drop re-checks that the image still exists");
            Require(shell.Design.Layers.Count == 2, "a vanished image adds no layer");

            bool importStateChanged = false;
            shell.Design.ImportImagesCommand.CanExecuteChanged += (_, _) => importStateChanged = true;
            shell.SetBusy(true);
            Require(importStateChanged && !shell.Design.ImportImagesCommand.CanExecute(null),
                "busy disables the import command");
            Require(Raise(view, files, DragDrop.PreviewDragOverEvent).Effects == DragDropEffects.None,
                "busy hover rejects import");
            Raise(view, files, DragDrop.PreviewDropEvent);
            Wait(shell.Design.ActiveImportTask);
            Wait(shell.Design.ImportImagesAsync([first]));
            Require(shell.Design.Layers.Count == 2, "busy drop and shared import leave layers unchanged");
            shell.SetBusy(false);
            CheckPortableDesign(shell, root, first, second);
        }
        finally
        {
            shell.Design.ClearLayers();
            Directory.Delete(root, recursive: true);
        }
    }

    private static void CheckPortableDesign(ShellViewModel shell, string root, string first, string second)
    {
        // A second first.PNG from another directory must never shadow the first.
        string other = Path.Combine(Directory.CreateDirectory(Path.Combine(root, "other")).FullName, "first.PNG");
        PngBitmapEncoder encoder = new();
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(
            2, 4, 96, 96, PixelFormats.Bgra32, null, new byte[32], 8)));
        using (var output = File.Create(other)) encoder.Save(output);
        Wait(shell.Design.ImportImagesAsync([other]));
        shell.Design.Layers[1].IsVisible = false;
        shell.Design.Layers[1].RotationDeg = 23;
        byte[] expected = File.ReadAllBytes(first);
        File.Delete(first);
        File.Delete(second);
        File.Delete(other);
        var project = new ProjectDocument(ProjectJsonStore.CurrentSchemaVersion, "Portable", ProjectDocument.CdFamily,
            new ProjectGeometry(24, 58, 359849), shell.Design.CaptureLayers(),
            new ProjectOutputs(Path.Combine(root, "out.wav"), false, "", "TEST", false),
            null, null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        string file = Path.Combine(root, "shared.discproj");
        ProjectJsonStore.Save(file, project);
        var json = JsonNode.Parse(File.ReadAllText(file))!;
        Require((int)json["schemaVersion"]! == 6 && json["images"]!.AsObject().Count == 2
            && json["layerImages"]!.AsObject().Count == 3
            && json["layers"]!.AsArray().All(layer => !layer!.AsObject().ContainsKey("imageId")),
            "three layers store only two distinct originals");
        var loaded = ProjectJsonStore.Load(file);
        Require(loaded.Layers.All(layer => !Path.IsPathRooted(layer.ImagePath))
            && loaded.Layers[0].ImageBytes!.SequenceEqual(expected), "original bytes survive without source paths");
        var preload = shell.Design.PreloadLayerImagesAsync(loaded.Layers);
        Wait(preload);
        shell.Design.LoadLayers(loaded.Layers, preload.Result);
        var layers = shell.Design.Layers;
        Require(layers.Count == 3 && layers[0].BaseHeightMm > layers[0].BaseWidthMm
            && layers[2].BaseWidthMm > layers[2].BaseHeightMm
            && !layers[1].IsVisible && layers[1].RotationDeg == 23, "same-name images and hidden layers reopen correctly");
        layers.RemoveAt(0);
        ProjectJsonStore.Save(file, loaded with { Layers = shell.Design.CaptureLayers() });
        Require(ProjectJsonStore.Load(file).Layers.Count == 2
            && JsonNode.Parse(File.ReadAllText(file))!["images"]!.AsObject().Count == 1,
            "resave keeps used artwork and removes unreferenced images");
        json["images"]![json["images"]!.AsObject().First().Key] = "AQID";
        File.WriteAllText(file, json.ToJsonString());
        try { ProjectJsonStore.Load(file); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("damaged embedded image was accepted");
    }

    private static void Wait(Task task)
    {
        if (task.IsCompleted)
        {
            task.GetAwaiter().GetResult();
            return;
        }

        DispatcherFrame frame = new();
        task.ContinueWith(
            _ => frame.Continue = false,
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
        if (!task.IsCompleted)
        {
            Dispatcher.PushFrame(frame);
        }

        task.GetAwaiter().GetResult();
    }

    // WPF creates these arguments internally during an OLE drag session.
    private static DragEventArgs Raise(UIElement target, IDataObject data, RoutedEvent routedEvent,
        DragDropEffects allowed = DragDropEffects.Copy)
    {
        DragEventArgs args = (DragEventArgs)Activator.CreateInstance(typeof(DragEventArgs),
            BindingFlags.Instance | BindingFlags.NonPublic, null,
            [data, DragDropKeyStates.LeftMouseButton, allowed, target, new Point()], null)!;
        args.RoutedEvent = routedEvent;
        target.RaiseEvent(args);
        return args;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
