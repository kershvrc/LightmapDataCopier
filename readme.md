# Lightmap Data Copier

A Unity Editor utility window (`LightmapDataCopier`) that copies baked lightmap assignments (`lightmapIndex` and `lightmapScaleOffset`) from a baked source hierarchy to a target hierarchy by matching `GameObject` names across child `Renderer` components, with full `Undo` and dirty-state tracking.

## Features

- **Recursive Name Matching:** Scans `Renderer` components under **Source Root** and **Target Root** (including inactive objects) and pairs matching `GameObject` names.
- **Duplicate Name Queueing:** Handles repeated object names in traversal order instead of dropping extra matches.
- **Root Renderer Option:** Toggle whether the root `GameObject` itself is included along with child objects.
- **Case-Sensitivity Toggle:** Switch between case-sensitive and case-insensitive `GameObject` name matching.
- **Duplicate Light Cleanup:** Optionally disables active `Light` components under the target hierarchy when sharing baked lighting from a master room or template.
- **Undo & Scene Dirty Support:** Records `Undo` per modified `Renderer` and `Light` component and marks objects dirty so changes persist when saving scenes or prefabs.

## Installation

1. Save `LightmapDataCopier.cs` into your Unity project at:

   ```text
   Assets/Editor/LightmapDataCopier.cs
   ```

2. Wait for Unity to compile scripts.
3. Open the tool from the top menu bar via **Tools > Lightmap Data Copier**.

## Usage

1. Bake lighting on your **Source Root** object (such as a master room or template).
2. Open **Tools > Lightmap Data Copier**.
3. Assign **Source Root (Baked)** and **Target Root (Destination)** in the Editor window.
4. Configure options as needed:
   - **Also Copy Root Renderer:** Includes a `Renderer` attached directly to the root `GameObject`s.
   - **Case-Sensitive Name Match:** Matches `GameObject` names with exact casing when enabled.
   - **Disable Lights Under Target:** Disables `Light` components under **Target Root** so duplicate lights do not fire on shared-bake instances.
5. Verify the matched `Renderer` count shown in the window and click **Copy Lightmap Data**.
6. Inspect a target child `Renderer` (or enter Play mode) to confirm `lightmapIndex` and `lightmapScaleOffset` match the source, then save your scene or prefab.

## Notes & Best Practices

- **Matching Geometry & Lightmap UVs:** Only share baked lightmap data across identical static meshes with matching scale and valid non-overlapping lightmap UVs (`UV2`), where surrounding shadows and bounce lighting do not differ.
- **Rebaking:** Re-run **Copy Lightmap Data** after rebaking the source object so target renderers stay aligned with updated lightmap indices and scale/offset values.
- **Light Probes & Reflection Probes:** Lightmap copying updates baked `Renderer` lightmap assignments—verify light probes and reflection probes separately for dynamic objects or distinct world positions/rotations.
	
## License

MIT License

Copyright (c) 2026 kershvrc

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.