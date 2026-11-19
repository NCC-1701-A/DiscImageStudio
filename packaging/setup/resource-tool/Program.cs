using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Security.Cryptography;
using System.Text.Json;

// Inspect metadata and resources without loading or executing the Windows application.
using var assembly = AssemblyDefinition.ReadAssembly(args[0]);
Directory.CreateDirectory(args[1]);
var resources = new List<object>();
foreach (var resource in assembly.MainModule.Resources.OfType<EmbeddedResource>())
{
    if (Path.GetFileName(resource.Name) != resource.Name)
        throw new InvalidDataException("Resource name must be a filename.");
    byte[] data = resource.GetResourceData();
    File.WriteAllBytes(Path.Combine(args[1], resource.Name), data);
    resources.Add(new { name = resource.Name, bytes = data.Length,
        sha256 = Convert.ToHexString(SHA256.HashData(data)) });
}
IEnumerable<TypeDefinition> Types(TypeDefinition type) =>
    new[] { type }.Concat(type.NestedTypes.SelectMany(Types));
var types = assembly.MainModule.Types.SelectMany(Types).ToArray();
var strings = types.SelectMany(type => type.Methods.Where(method => method.HasBody)
    .SelectMany(method => method.Body.Instructions
        .Where(instruction => instruction.OpCode == OpCodes.Ldstr)
        .Select(instruction => new { method = method.FullName, value = (string)instruction.Operand })))
    .ToArray();
var constants = types.SelectMany(type => type.Fields.Where(field => field.HasConstant)
    .Select(field => new { field = field.FullName, value = field.Constant })).ToArray();
Console.WriteLine(JsonSerializer.Serialize(new {
    assembly = assembly.Name.FullName, architecture = assembly.MainModule.Architecture.ToString(),
    runtime = assembly.MainModule.RuntimeVersion,
    references = assembly.MainModule.AssemblyReferences.Select(reference => reference.FullName),
    resources, strings, constants
}, new JsonSerializerOptions { WriteIndented = true }));
