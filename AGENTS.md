# AGENTS.md

## Context

A library for detecting the type of a file based on header bytes rather than file extension.

## Commands

- Build: `dotnet build`
- Test: `dotnet test`
- Create NuGet package: `dotnet pack`

## Coding Conventions

- Use standard Microsoft C# coding conventions.
- Include XML documentation for all public members.
- The package uses semantic versioning.
- Preserve public API compatibility for existing callers.  Changing public signatures, nullability, base types, or behavior may require a documented breaking change.
- Maintain compatibility with all target frameworks in `src\FileSignatures\FileSignatures.csproj`, including .NET Standard 2.0 and 2.1.
- Keep nullable annotations and AOT/trimming compatibility in mind, especially for public APIs and reflection-based discovery.

## Boundaries

- New formats are implemented as concrete types inherited from `FileFormat`.
- Prefer detecting a format using only the header bytes.
- Use `FileFormat` constructor parameters to define the signature, required header length, signature offset, media type, and extension.  `HeaderLength` determines how many bytes are required; use `int.MaxValue` for formats that require reading the entire file or parsing a representation.
- Avoid reading the entire stream to detect a format.  If this is required, implement `IFileFormatReader`, return a representation of the file in `Read`, and use the `IsMatch(IDisposable? file)` method to determine the format from the representation.
- `IFileFormatReader.Read` should return `null` for a stream that cannot be converted into the required representation.  Do not leave resources undisposed; the inspector disposes the representation after matching.
- Built-in formats require a parameterless constructor and must be registered in `GetBuiltInFormats()` in `FileFormatLocator.cs` so the default `FileFormatInspector` discovers them.
- The IANA media type registry (https://www.iana.org/assignments/media-types) is considered to be the canonical source for media types.  Prefer passing one of the registered media types as the `mediaType` parameter for a format.
- If an IANA registry does not exist for a format then pass a string in the format `type/subtype` where type is one of the following values: `application`, `audio`, `font`, `image`, `text`, `video`.
- If multiple extensions exist for a given format then prefer the most commonly used, if known.
- Streams passed to `DetermineFileFormat` must be seekable.  Format implementations should normally preserve the stream position or follow the existing inspector behavior, which resets it to the original position.

## Testing

- New formats should include a very small sample file in test\FileSignatures.Tests\Samples and the `SamplesAreRecognised` test in `FunctionalTests.cs` should be updated to verify that the sample is recognised as the formats media type.
- Add focused unit tests for format-specific matching behavior, offsets, header lengths, invalid representations, or reader implementations when those behaviors are not covered by `FunctionalTests.cs`.
- Run `dotnet build` and `dotnet test` after the change.

## New Format Checklist

1. Create a concrete `FileFormat`-derived type, using the smallest possible header or an `IFileFormatReader` implementation only when header detection is insufficient.
2. Choose the canonical IANA media type and preferred extension.
3. Register built-in formats in `FileFormatLocator.GetBuiltInFormats()`.
4. Add a very small sample under `test\FileSignatures.Tests\Samples`.
5. Add an `InlineData` entry to `FunctionalTests.SamplesAreRecognised`.
6. Add any necessary focused unit tests and run the build and test suite.