## Material-Editor by [ousnius](https://github.com/ousnius)
A small UI application to edit BGSM/BGEM material files.

[![.NET](https://github.com/ousnius/Material-Editor/actions/workflows/dotnet.yml/badge.svg)](https://github.com/ousnius/Material-Editor/actions/workflows/dotnet.yml)

Original decoding of version 2 files by [gibbed](https://github.com/gibbed) (rick 'at' gibbed 'dot' us).  
Additional work by [jonwd7](https://github.com/jonwd7) on version 20 and more.

### TruePBR
Fallout 4 BGSM files can carry a Community Shaders TruePBR material, edited on the TruePBR tab. A material with it is saved as JSON: the vanilla keys plus a `TruePBR` object (`version`, `common`, `textures`, `features`, `parameters`). Keys it leaves out take the vanilla values. Saving is refused while the section is invalid.
