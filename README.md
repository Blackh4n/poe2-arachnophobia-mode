# PoE2 Arachnophobia Mode

A small Windows tool that hides the legs, fangs and hair of spider monsters in Path of Exile 2. The body stays visible, so you can still see and fight them.

![screenshot](docs/screenshot.png)

## Why I made this

Hi! First, I want to say that I made this little project without any bad intentions toward the game or its developers. I'm just a casual employed gamer, and I have arachnophobia.

I first ran into the game's incredibly realistic spiders in the Traitor's Passage. I'll be honest, I hit Alt+F4 right away. I looked around online and found out the game has no official option for this.

I can kind of understand why the developers haven't done it. Once they start, people will probably expect options for every other phobia too. But it's honestly not a hard thing to do, especially when you have the source code. I get that the game feeds on how creepy these monsters are, along with a lot of other scary stuff, and that might be part of its identity. Still, it's sad that people with this fear have to miss out on the rest of such an amazing game.

I was really bummed when I couldn't keep playing that area, so I ended up making this. It's simple to use and everything is open source. You can clone the repo and build it yourself, or grab the ready-made build from the Releases tab and use it right away. More details are below.

To GGG, one humble request: please don't ban people who use this mod because they need it. This project was made with no bad intent, and I really believe the people using it don't have any either. You might not want your game files edited like this, and that's completely understandable. In that case, please consider adding a simple option like this to the game itself. Then nobody would have to use sketchy workarounds like this one. Thanks.

## What it changes (and what it doesn't)

- Only monsters that the game's own data tags as `spider`.
- Scorpions, insects and other creature types are not touched.
- In each of these monster files, it only adds model part names to the `hide_segments` line. Nothing else in the game files is changed.
- Before writing, it checks every part name against the monster's model files. If a name is missing (for example after a game update), that monster is skipped and the error is shown. A wrong name is never written.
- Pets, cosmetics (MTX), critters and map decorations are not touched.

## Disclaimer

This tool edits your game files. Use it at your own risk. I'm not responsible for anything that happens because you used it, including account bans or suspensions, game problems or lost data. It comes as is, with no warranty.

This project is not affiliated with or endorsed by Grinding Gear Games.

## Usage

1. Close the game.
2. Download the latest release and unzip it. Keep `oo2core.dll` next to `Arachnophobia.exe`.
3. Run `Arachnophobia.exe` and click **Hide spiders**.

To undo it, click **Restore original**.

After a game update, Steam can replace the changed files. Run the tool again. If it shows an error, click **Copy log** and open an issue with the log.

Only the Steam version is supported for now.

## Monsters

All of these are already patched. A checked box means I saw that enemy in game myself and confirmed it works. If it isn't checked yet, I just haven't run into it in game, so I can't confirm it.

If you see one of the unchecked enemies and it looks right, let me know by opening an issue, or send a pull request that checks the box. Even though I haven't seen them all, the patch uses the same method for every enemy, so they will very likely all work fine.

- [x] Vault Lurker
- [x] Black Strider
- [ ] Soot Weaver
- [ ] Black Strider (Runemarked)
- [ ] Cinder Spider
- [ ] Slab-clotted Crawler
- [ ] Bloated Crawler
- [ ] Viscid Crawler
- [ ] Bloated Crawler (Tumour)
- [ ] Writhing Terror
- [ ] Congealed Crawler
- [ ] Boneflesh Crawler
- [ ] Krell Throatgnasher
- [ ] Skullbearer
- [ ] Krell Skullcrawler
- [ ] Cask Crawler
- [ ] Fettered Spider
- [ ] The Aberration
- [ ] Wicked Amalgam

Found a spider enemy I missed, or one that looks wrong? Open an issue with its name and where you saw it, and I'll add it to the patch list or fix it.

## Building

Requirements: .NET 10 SDK and the Visual Studio C++ build tools (for Native AOT).

LibGGPK3 is not included in this repo. Before building:

1. Download the [LibGGPK3 v2.7.5](https://github.com/aianlinb/LibGGPK3/releases/tag/v2.7.5) source code and unzip it into `vendor/LibGGPK3`.
2. Download `win-x64.zip` from the same release and copy `oo2core.dll` from it into `vendor/release/win-x64`.

```
dotnet publish src/Arachnophobia -c Release -r win-x64 -o publish
```

`tools/SpiderScan` is a read-only helper to list, extract and search game files.

## Credits and license

- [LibGGPK3](https://github.com/aianlinb/LibGGPK3) by aianlinb (AGPL-3.0) reads and writes the game's bundle files.
- `oo2core.dll` (Oodle) comes from the LibGGPK3 release.

This project is licensed under the AGPL-3.0, see [LICENSE](LICENSE).
