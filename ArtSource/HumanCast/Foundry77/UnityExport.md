# Foundry 77 Unity export

The head polish is visual-only. Reuse the pre-edit rest anchors from `F77_ExportOverrides.json`; the changed skin landmarks on the portrait must not resize the neck or chest attachment. The brow image uses continuous alpha in Blender; preserve this with the one material override so the fine strands do not become solid black shapes in Unity. Other materials keep their previous modes.

From the repository root in PowerShell:

```powershell
& 'G:\Soft\Blender 5.1\blender.exe' --background 'ArtSource/HumanCast/Foundry77/Foundry77.blend' --python-exit-code 1 --python 'Tools/CharacterArt/export_street_human.py' -- (Get-Location).Path Heavy CAST_EXPORT 'ArtSource/HumanCast/Foundry77/F77_ExportOverrides.json'
python Tools/CharacterArt/check_street_humans.py Heavy
```
