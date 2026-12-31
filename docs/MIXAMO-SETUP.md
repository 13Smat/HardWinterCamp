# Mixamo animation setup

The survivor walk, run, idle, turns, and several work poses use Mixamo animations.
The GitHub repository is public, and Mixamo's license allows these clips inside a game
but does not allow redistributing the raw animation files. The FBX files are therefore
gitignored. Their `.meta` files are committed so clip GUIDs stay stable.

## Download

Sign in at https://www.mixamo.com and download each clip with these settings:

- Format: FBX for Unity (.fbx)
- Skin: Without Skin
- Character: Y Bot
- Frames per second: 30
- Keyframe reduction: none
- In Place: off for the walks, Injured Walk, Running, and Walking Turn 180

Save the files under these exact names in
`HardWinterCamp/Assets/ThirdParty/Mixamo/`:

| Mixamo animation | File name | Used for |
|---|---|---|
| Walking (Male Standard Walk) | `Y Bot@Walking.fbx` | Previous healthy walk; kept, no longer wired |
| Standing Walk Forward ("Walking Forwards") | `Y Bot@Standing Walk Forward.fbx` | Walk candidate; not used. On David the arms stay raised and bent, and the root travels about 40 degrees off forward |
| Walking, browser download `Y Bot@Walking (1).fbx` ("Male Hurried Walk") | `Y Bot@Male Hurried Walk.fbx` | Healthy walk |
| Happy Walk | `Y Bot@Happy Walk.fbx` | Walk candidate; not used. Larger elbow bend, but the bounce reads as upbeat |
| Walking Turn 180 | `Y Bot@Walking Turn 180.fbx` | Heading changes of 140 degrees or more while walking, with root motion. The imported clip turns right and is mirrored for left reversals |
| Injured Walk | `Y Bot@Injured Walk.fbx` | Injured walk |
| Running | `Y Bot@Running.fbx` | Run |
| Breathing Idle | `Y Bot@Breathing Idle.fbx` | Idle |
| Left Turn 90 | `Y Bot@Left Turn 90.fbx` | Left 90 degree turn |
| Right Turn 90 | `Y Bot@Right Turn 90.fbx` | Imported; right 90 degree turns mirror the left clip because this clip overshoots 90 degrees |
| Left Turn | `Y Bot@Left Turn.fbx` | Standing 180 degree left turn, used when a reversal starts from idle; mirrored for right reversals |
| Standing Melee Attack Downward | `Y Bot@Standing Melee Attack Downward.fbx` | Chop |
| Kneel | `Y Bot@Kneel.fbx` | Tend fire, trimmed to the kneeling portion |
| Picking Up | `Y Bot@Picking Up.fbx` | Forage / gather |

## Import

Open the project in Unity 6000.7.1f1. Then run, in batch mode or from the editor:

1. `HardWinterCamp.Editor.MixamoImport.ConfigureAndReport`
   Sets each file to Humanoid, Create From This Model. Walks, injured walk, run, and idle loop. Turn clips, including Walking Turn 180, do not loop.
   Locomotion keeps root motion on XZ.
2. `HardWinterCamp.Editor.MixamoWire.Run`
   Points `HWC_SurvivorAnimator.controller` at the Mixamo clips, loops chop and picking up,
   trims kneel to frames 95-190, and adds the turn states.

`Hard Winter Camp/Setup URP and 3D Art Assets` rebuilds the controller from the older CMU clips,
then reapplies these two Mixamo steps when `Y Bot@Walking.fbx` is present.

Do not commit the FBX files.
