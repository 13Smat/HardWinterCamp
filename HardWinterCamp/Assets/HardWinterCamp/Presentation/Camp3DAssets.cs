using HardWinterCamp.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardWinterCamp.Presentation
{
    public sealed class Camp3DAssets : ScriptableObject
    {
        public Material SnowGround;
        public Material CabinPlanks;
        public Material DarkTimber;
        public Material PineBark;
        public Material Stone;
        public Material GraniteRock;
        public Material CanvasTent;
        public Material PineNeedles;
        public Material SpruceBoughs;
        public Material SnowRoof;
        public Material WarmWindow;
        public Material CharcoalEmbers;
        public Material FabricBase;
        public Material SkinBase;
        public Material DarkLeather;
        public Material MetalTool;
        public Material SkyboxWinter;
        public Material ParticleSoft;
        public VolumeProfile PostProcessProfile;
        public GameObject BoulderPrefab;

        // Semi-realistic 3D character prefabs (MPFB2 CC0) & shared Humanoid AnimatorController
        public RuntimeAnimatorController SurvivorAnimatorController;
        public GameObject DavidPrefab;
        public GameObject ClaraPrefab;
        public GameObject MiloPrefab;
        public GameObject EliasPrefab;
        public GameObject NoraPrefab;

        // Semi-realistic environment prop prefabs
        public GameObject SpruceTreeAPrefab;
        public GameObject SpruceTreeBPrefab;
        public GameObject MedicalTentPrefab;
        public GameObject WinterRockPrefab;

        public GameObject ResolveCharacterPrefab(CharacterKind kind)
        {
            switch (kind)
            {
                case CharacterKind.David: return DavidPrefab;
                case CharacterKind.Clara: return ClaraPrefab;
                case CharacterKind.Milo:  return MiloPrefab;
                case CharacterKind.Elias: return EliasPrefab;
                case CharacterKind.Nora:  return NoraPrefab;
                default: return DavidPrefab;
            }
        }
    }
}
