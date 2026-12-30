<img src="https://www.heffaypresents.com/images/logos/logo-50px-prod.png" align=right alt="Heffay Presents" width="64px" height="64px">

# Cryengine Converter

[Cryengine Converter](https://www.github.com/Markemp/Cryengine-Converter) is a C# command-line tool that converts Cryengine game assets — `.cgf`, `.cga`, `.chr`, `.skin`, animation files — into portable 3D formats. Its USD output is what the [Cryengine Importer](https://github.com/Markemp/Cryengine-Importer) Blender add-on reads. It supports the major Cryengine variants, including traditional Cryengine games (MechWarrior Online, Crysis, Hunt: Showdown, Kingdom Come Deliverance, ArcheAge) and Star Citizen's proprietary `#ivo` binary format.

## What's new in v2

- **USD is the new default output format** — Universal Scene Description, written as text (`.usda`). Blender imports it natively with materials, skeletons, and animations intact.
- **glTF and GLB** are first-class outputs alongside Collada.
- **Star Citizen `#ivo` format support** — This app only supports the latest versions (currently 4.5+) as the game files change frequently while it's in 'alpha'.
- **Animations** — full support for `.caf`, `.dba`, and `.cal` animation files. Multi-clip assets export as separate files for Blender's NLA editor.
- **Texture pipeline** — DDS combine for split SC textures (`-unsplittextures`, or `-ut` for short), optional conversion to PNG/TIFF/TGA for glTF.
- **Multiple UV layers, vertex colors, full skeletal rigs** all export correctly.

### Since 2.0

- **2.1**: `-version`; `@listfile` input for converting many files in one run; `-gamedir` as the clearer name for `-objectdir`; USD meshes record their game-relative material file and submaterial (`cryengine:mtl`, `cryengine:submaterialIndex`, `cryengine:submaterialName`); animation clips carry motion metadata (`cryengine:moveSpeed`, `startRotation`, …) and additive clips are baked; every `.usda` names the converter version that wrote it.
- **2.2** (in development): `-animdb` converts only the animation databases or loose `.caf` clips you pick, instead of every one a character's `.chrparams` lists (some list hundreds).

## Installation

Two options on the [Releases page](https://github.com/Markemp/Cryengine-Converter/releases). Pick whichever fits.

### Option A — Installer (recommended)

Download `cgf-converter-setup-<version>.exe` and run it. The wizard installs to `%LocalAppData%\Programs\Cryengine Converter` (per-user, no UAC) by default and adds the install directory to your `PATH`. It also installs [DDS-Unsplitter](https://github.com/Markemp/DDS-Unsplitter), which the Blender add-on uses for split textures that no model names. Uninstall via Settings → Apps cleans up everything including the PATH entry.

### Option B — Loose executable

Download `cgf-converter.exe` directly and drop it into a folder that's already on your `PATH` (e.g. `D:\scripts\`). It's a single self-contained Windows executable (~120 MB) — no .NET install required.

### "Windows protected your PC" — SmartScreen warning

The installer is code-signed (certificate by the [SignPath Foundation](https://signpath.org)), but Microsoft Defender SmartScreen still shows an "unrecognized app" warning until enough people have installed a given release for it to build reputation. This is expected for a new open-source release and **does not** mean the download is unsafe — you can confirm the signature yourself in the next step.

To proceed, click **More info**:

![SmartScreen warning — click More info](docs/images/smartscreen-1.png)

Then verify the publisher reads **SignPath Foundation** and click **Run anyway**:

![SmartScreen — verify publisher, then click Run anyway](docs/images/smartscreen-2.png)

If you'd rather not see this at all, use [Option B](#option-b--loose-executable) — the loose `.exe` still triggers SmartScreen on first run but you can also right-click it → **Properties → Unblock** before launching.

### After install

Open a **new** terminal window — existing ones won't see the PATH change. We recommend [Windows Terminal](https://aka.ms/terminal) with a PowerShell tab for the best command-line experience. Verify with:

```powershell
cgf-converter -usage
```

### Silent install (CI / Docker / pipelines)

The installer is built with [Inno Setup](https://jrsoftware.org/isinfo.php) and supports the standard Inno silent-install switches:

```powershell
# Silent, per-user, adds to PATH (recommended for CI runners)
cgf-converter-setup-<version>.exe /VERYSILENT /CURRENTUSER

# Silent, all users (requires elevation)
cgf-converter-setup-<version>.exe /VERYSILENT /ALLUSERS

# Silent, no PATH edit (when CI manages its own PATH)
cgf-converter-setup-<version>.exe /VERYSILENT /CURRENTUSER /TASKS=""

# Silent uninstall
& "$env:LOCALAPPDATA\Programs\Cryengine Converter\unins000.exe" /VERYSILENT
```

Useful additional switches:

| Switch | Effect |
|---|---|
| `/SILENT` | Progress bar only, no wizard dialogs |
| `/VERYSILENT` | No UI at all |
| `/SUPPRESSMSGBOXES` | Auto-accept any popup prompts (combine with `/SILENT`) |
| `/DIR="path"` | Override install directory |
| `/LOG="path"` | Write install log to file (useful for pipeline debugging) |
| `/?` | Show all available switches |

Inno Setup broadcasts the PATH change immediately, but the **current process** still has the old environment. In CI, this rarely matters because each step typically starts a fresh shell. If a single step needs to install and then run `cgf-converter` immediately, append the install dir to `$env:Path` manually:

```powershell
.\cgf-converter-setup-<version>.exe /VERYSILENT /CURRENTUSER
$env:Path += ";$env:LOCALAPPDATA\Programs\Cryengine Converter"
cgf-converter -usage
```

## Quick start

You'll need a Cryengine game with the `.pak` files extracted (use [7-Zip](https://www.7-zip.org/) — right-click → "7-Zip → Extract Here"). After extracting, you'll have a directory tree with `Objects/`, `Textures/`, `Materials/` at the top — we'll call this the **data directory**.

```powershell
PS> cgf-converter <asset-file> -gamedir <path-to-data-directory>
```

Concrete example, converting River City's truck from MechWarrior Online:

```powershell
PS D:\depot\mwo\Objects\environments\city\rivercity_truck> cgf-converter rivercity_truck.cgf -gamedir D:\depot\mwo
```

This produces `rivercity_truck.usda` next to the source file, ready to import into Blender via **File → Import → Universal Scene Description**.

> **The single most important argument is `-gamedir`.** Cryengine assets reference materials and textures using paths *relative to the data directory*. Without `-gamedir`, the converter can't find them and falls back to default materials. Pass it on every conversion. (`-objectdir` and `-datadir` are older names for it and still work.)

## Output formats

| Format    | Flag      | When to use                                                                 |
|-----------|-----------|-----------------------------------------------------------------------------|
| **USD**   | `-usd`    | **Default. Recommended for Blender.** Materials, skeletons, animations.     |
| glTF      | `-gltf`   | Game engines (Unity, Unreal, Godot), web viewers. Folder of files.          |
| GLB       | `-glb`    | Same as glTF, single self-contained file with embedded textures.            |
| Collada   | `-dae`    | Maya / 3DS Max workflows, anything that won't take USD.                     |
| Wavefront | `-obj`    | **Deprecated.** No skinning, no animation, limited materials.               |

**Recommendation:** start with USD. Switch to something else only if you hit a specific problem.

## Common workflows

### Convert all assets in a directory

```powershell
PS> cgf-converter *.cga -gamedir D:\depot\mwo
```

### Recursive conversion across a subtree

```powershell
PS> Get-ChildItem -Recurse -Include *.cga,*.cgf,*.chr,*.skin |
      ForEach-Object { cgf-converter $_.FullName -gamedir D:\depot\mwo }
```

Starting the converter once per file is slow. It's faster to list the files in a text file, one per line, and convert them in one run with `@` (PowerShell needs the quotes):

```powershell
PS> Get-ChildItem -Recurse -Include *.cga,*.cgf | ForEach-Object FullName | Set-Content files.txt
PS> cgf-converter "@files.txt" -gamedir D:\depot\mwo
```

> **Heads up:** running this on the entire `Objects` folder of a real Cryengine game will produce tens of gigabytes of output and take an hour or more. Pick the subdirectory you actually need.

### Convert a skeletal asset with animations

```powershell
PS> cgf-converter boar.chr -anim -gamedir D:\depot\KCD2
```

The `-anim` flag pulls in the `.chrparams` and the `.dba`, `.caf` and `.cal` animation files it lists. An asset with several clips also gets one `<asset>_anim_<clip>.usda` per clip, which can be loaded as separate actions in Blender's NLA editor.

Big characters can list hundreds of animation databases (KCD2's `male.chr` lists 270), more than fit in memory at once, and the text output is about 27 times the size of the `.dba`. Pick the databases you want with `-animdb`, as often as you like; wildcards work:

```powershell
PS> cgf-converter male.chr -gamedir D:\depot\KCD2 -animdb Animations/humans/male/male_baker.dba -animdb "Animations/humans/male/male_combat*.dba"
```

`-animdb` also takes loose clips: a `.caf`, or a folder of them. A `.chrparams` can take every `.caf` under its folders (KCD2's male takes 2,041, mostly cutscene parts in `cinematics/<cutscene>/`):

```powershell
PS> cgf-converter male.chr -gamedir D:\depot\KCD2 -animdb "Animations/humans/male/cinematics/cin_m0110t_prepadeni__intro_cutscene_p01/*.caf"
```

`-animdb` implies `-anim` and replaces the `.chrparams` list, loose `.caf` entries included.

### Split textures - combining split DDS textures

Many modern CryEngine games ship their DDS textures split across multiple files (`*.dds.0`, `*.dds.1`, ...). Pass `-unsplittextures` (or `-ut`) to combine them before materials are written:

```powershell
PS> cgf-converter AEGS_Avenger.cga -ut -gamedir D:\depot\SC4.6\Data
```

## Full CLI reference

```
cgf-converter <input>... [options]
cgf-converter -usage | -version

CryEngine Converter v<version>

Input
  <input>              .cgf .cga .chr .skin .anim .soc .caf .dba file(s), or leveldata.xml (terrain).
                       Wildcards are allowed, e.g. *.cga. Repeat for more files.
  @<listfile>          A UTF-8 text file of inputs, one per line. Blank lines and lines starting with # are ignored.
                       In PowerShell, quote it: "@files.txt".
  -infile <input>      Same as a bare <input> (also -inputfile).
  -gamedir <dir>       The game's root folder, where the .pak files were extracted (it holds Objects/, Textures/...).
                       Highly recommended: materials and textures are found relative to it. Defaults to the current
                       folder. Repeatable. Older names: -objectdir, -datadir. Pack files may take options in the
                       form some.pack.file?key=value&key2=value2.
  -mtl <file>          Use this material file (or a comma-separated list) instead of the one the model names
                       (also -mat, -material).

Output
  -usd                 USD text (.usda), the default; Blender imports it natively (also -usda).
  -gltf                glTF: a .gltf and .bin pair.
  -glb                 Binary glTF, textures embedded (expect large files).
  -dae                 Collada (also -collada).
  -obj                 Wavefront (not supported; also -object, -wavefront).
  -outputdir <dir>     Write output here instead of next to each input (also -out, -outdir).
  -pp                  Recreate each input's folder path under the output folder (also -preservepath).
  -noconflict          Append _out to output file names (also -noconflicts).
  -keepext             Keep a .chr's or .skin's extension in its output names (model.chr.usda, and its clips
                       model.chr_anim_<clip>.usda), apart from a model.cgf of the same name (also -keepextension).

Textures
  -notex               Leave textures out of the output.
  -ut                  Combine split DDS textures (*.dds.0, *.dds.1, ...) with DDS Unsplitter first
                       (also -unsplittextures).
  -png | -tif | -tga   Reference existing .png/.tif/.tga files instead of .dds (Collada, glTF text);
                       -tiff works too.
  -embedtextures       Embed textures in glTF text output. GLB always embeds them as PNG.

Filtering (regular expressions, case-insensitive; each repeatable)
  -en <regex>          Skip nodes whose names match (also -excludenode).
  -em <regex>          Skip meshes whose material names match (also -excludemat).
  -es <regex>          Skip meshes whose material uses a matching shader (also -excludeshader).

Animation
  -anim                Include animations: the .chrparams, and the .dba, .caf and .cal files it lists
                       (also -animations). A model with several clips also gets one <model>_anim_<clip>.usda per clip.
  -animdb <.dba|.caf>  Load only this animation database, or loose clip, instead of everything the .chrparams lists
                       (game-relative or absolute). Repeatable; wildcards allowed, e.g.
                       "Animations/humans/male/male_combat*.dba" or "Animations/humans/male/cinematics/<cutscene>/*.caf".
                       Implies -anim.

Other
  -mt <n>              Convert up to n files at once; 0 (the default) uses every core (also -maxthreads).
  -loglevel <level>    verbose, debug, info, warning, error, critical or none.
  -sl                  Split terrain into its layers (glTF terrain only; also -splitlayer, -splitlayers).
  -smooth, -group      Smooth faces; group meshes into one model (Wavefront only).
  -usage               Print this text.
  -version             Print the converter's version and exit (also --version).
```

Run `cgf-converter -usage` for the always-current list.

## Tutorial videos

New videos covering 2.2 and Cryengine Importer 4.0 will follow their release. The 2017 series uses an older version of the tool (Collada-only, no animation) and shouldn't be used as a guide for v2 workflows — but the asset extraction and Blender setup parts are still relevant:

- [Original Part 1: Converting CryEngine Files](https://www.youtube.com/watch?v=6WoA2ubTZ0k) (2017)
- [Original Part 2: Bulk Convert and Import Mechs / Prefabs](https://www.youtube.com/watch?v=oBJzNdzFIxM) (2017)

## Reporting bugs and contributing

- File issues at [github.com/Markemp/Cryengine-Converter/issues](https://github.com/Markemp/Cryengine-Converter/issues).
- Pull requests welcome — see [CONTRIBUTING.md](CONTRIBUTING.md) and [DEVNOTES.md](DEVNOTES.md).
- Project structure and architecture are documented in [CLAUDE.md](CLAUDE.md).

## Code Signing Policy

Free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

| Role | Members |
|------|---------|
| Approvers | [Owners](https://github.com/orgs/Markemp/people?query=role%3Aowner) |
| Committers | [Contributors](https://github.com/Markemp/Cryengine-Converter/graphs/contributors) |

**Privacy policy:** This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it. See also the [Heffay Presents Privacy Policy](https://www.heffaypresents.com/Privacy).

## License

See the `LICENSE` file for license details.
