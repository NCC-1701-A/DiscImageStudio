// Lists, for a publish folder, every managed assembly reference that does not resolve to a file
// in the folder (after an optional removal set). Usage: dotnet run refcheck.cs -- <folder> [removed names...]
// CI compares the output with refcheck-expected.txt: the facades .NET ships unresolved anyway and
// the WinForms paths of WPF's XPS viewer, which the app never reaches.
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
var folder = args[0];
var removed = new HashSet<string>(args.Skip(1), StringComparer.OrdinalIgnoreCase);
var present = new HashSet<string>(Directory.GetFiles(folder, "*.dll").Select(Path.GetFileNameWithoutExtension)
    .Where(n => !removed.Contains(n!))!, StringComparer.OrdinalIgnoreCase);
present.UnionWith(Directory.GetFiles(folder, "*.exe").Select(Path.GetFileNameWithoutExtension)!);
foreach (var file in Directory.GetFiles(folder, "*.dll").Concat(Directory.GetFiles(folder, "*.exe")).OrderBy(f => f))
{
    var name = Path.GetFileNameWithoutExtension(file);
    if (removed.Contains(name)) continue;
    try
    {
        using var stream = File.OpenRead(file);
        using var pe = new PEReader(stream);
        if (!pe.HasMetadata) continue;
        var md = pe.GetMetadataReader();
        foreach (var handle in md.AssemblyReferences)
        {
            var reference = md.GetString(md.GetAssemblyReference(handle).Name);
            if (!present.Contains(reference) && reference != "mscorlib" && reference != "netstandard")
                Console.WriteLine($"{name} -> {reference}");
        }
    }
    catch (BadImageFormatException) { }
}
