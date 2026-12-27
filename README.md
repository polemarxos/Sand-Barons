# Sand Barons (alpha)

PC co-op (1–4) desert automation game: start with a tiny spoon, end with a sand empire and tame sandworms. Unity 6000.0.84f1.

- `Assets/SandBarons/Scripts/Core`: all the rules, plain C#, tested by `Tools/CoreTest` (`dotnet run -c Release`).
- `Tools/Art/models.py`: every model, made with Blender's Python module. `Tools/Art/fetch_art.py`: CC0 textures from Poly Haven. `Tools/Art/pick_sounds.py`: CC0 recordings from freesound.org.
- `Tools/UnityCheck`: `dotnet build` checks that the game scripts compile.
- Push to `dev`: the game is built and plays by itself, pictures in the `screens` artifact. Push to `main`: Windows build and a new release.

Fonts: Sofia Sans Condensed (OFL). Textures: Poly Haven (CC0). Sounds and music: freesound.org (CC0), listed in `Assets/SandBarons/Resources/Audio/CREDITS.txt`.
