using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("DiscImageStudio.ArchitectureTests")]
// The WinUI front end reuses the view models and services as they are; only its UI is separate.
[assembly: InternalsVisibleTo("DiscImageStudio.WinUI")]
