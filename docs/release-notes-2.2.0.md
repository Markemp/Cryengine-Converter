# Cryengine Converter 2.2.0

Released alongside [Cryengine Importer 4.0](https://github.com/Markemp/Cryengine-Importer) for Blender 5, which needs this version for animations and Star Citizen.

## New

- **`-animdb <database>`**: convert only the animation databases you choose (repeatable, implies `-anim`), instead of every database a `.chrparams` lists. It also takes loose `.caf` clips and wildcards (`<folder>/*.caf`), e.g. a KCD2 cutscene's folder. Clips chosen this way always get their own `<model>_anim_<clip>.usda`, leaving the model's file alone (#285, #293, #301).
- **`-keepext`**: a `.chr` or `.skin` writes `<name>.chr.usda` / `<name>.skin.usda`, so it no longer overwrites a `.cgf`/`.cga` of the same name (351 Star Citizen models share one) (#291).
- **Star Citizen**: vertex colours are written correctly (paint wear, cavity AO), and `-ut` combines every material layer's textures, not only those in the USD (#289).
- **Star Citizen's second UV map**: models that have one (many ships, some hair) get it in USD as `primvars:st2`.
- **Star Citizen outfits' decals** (badges, labels, stitching): their own UV map, packed in the vertex colours, is unpacked into USD as `primvars:st_decal` (#209).
- **Models whose `.mtl` is a single material** get it in USD whatever number they ask for, as in the game (some Star Citizen eyebrows came out with none).
- **Star Citizen's body zones**: bodies and outfits cut into the pieces the game hides under other clothes get each face's zone number in USD as `primvars:zone`.
- **Misplaced models**: a `.cgf` with a single mesh is written at its origin, as the game loads it. Its node's position in the file, often left over from the artist's scene, put some models hundreds of metres out of place in levels and turned others on their side (about 600 of MWO's models). Convert affected models again (#311).
- **Models that failed with "output char buffer is too small"** convert: some files hold junk where text is expected (MWO's `rivercity_duct_long.cgf` and River City's river walls) (#312).
- **`.anm` clips** (animated `.cga` parts: Crysis 3 doors and machines, MWO weapon recoil and pod doors): with `-anim`, an older `.cga` with clips gets a skeleton of its nodes, each part bound to its own, and its clips as animations, in USD output only (#307).
- `-usage` lists every option, and is printed when an option is missing its value (#287, #288).

## Fixes

- Star Citizen ship hulls (and some hair) get their real normals: their second UV map was read as normals, which left panels blotchy and canopies milky. **Convert affected ships again.**
- Star Citizen animations: packed positions are read one axis after another, and key frames from the time header's bitmask. Landing gear and other parts no longer come apart in mid-animation (#298, #299).
- KCD2 models are no longer 6–12× too large: vertices are scaled to the bounding box only when Star Citizen packed them (#302). **Reconvert KCD2 models converted with 2.1.x by hand.**
- Crysis 3: split textures (no bare `.dds`, the header in `.dds.0`) are named as the combined `.dds` with `-ut`, not as `.dds.1`, which Blender can't read (#306).
- Some character skins (about 1 in 8 of Crysis 3's: Psycho's head and body, CELL soldiers) no longer sit up to 1.6 m below their skeleton in USD (#309).
- USD files that wouldn't open because a mesh and a child node had the same name (Crysis 3's `vtol_cutscene.cga`) now do (#310).
- A file the converter can't read, such as a `.cdf`, is reported as a failure. It used to say "Rendered" and write nothing (#308).
- A model given by an absolute path finds its `.anm` clips (#307).
- Textures resolve in the game folder, never the working directory (#295).
- An empty or missing `MaterialRef` keeps its slot (#294).
- Multithreaded conversions: chunk ids and the file system's existence cache are now thread-safe. Before, about 1 model in 8 could fail in large batches (#290, #303).

## Performance and memory

- Material serializers are built once instead of leaking an assembly per `.mtl` (#296), and `-ut` combines each texture once per run (#297). A batch of the Carrack's 100 largest models now peaks at about 1.4 GB, and 300 of its models convert about 15 times faster with `-ut` when their textures are already combined.

## Textures (DDS-Unsplitter 1.4.0)

- Uses DDS-Unsplitter 1.4.0 (#292, #304, #315), and the installer now installs its `DDS-Unsplitter.exe` too (#313): the Blender add-on uses it for split textures that no model names. **1.3.0 and earlier could combine a texture with the files of others whose names start the same** (`glass_screen_1_a_mask` took `_mask_b`'s), overwriting it with no backup. Textures combined by older versions may be damaged: restore from a `.dds.0` if there is one, otherwise extract them from the game again.
- Combined `_ddna` normal maps keep their gloss in a sibling `_ddna_gloss.dds`.

**Full Changelog**: https://github.com/Markemp/Cryengine-Converter/compare/v2.1.2...v2.2.0
