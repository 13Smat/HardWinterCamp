using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public sealed class CharacterArtTests
    {
        [Fact]
        public void Resolves_all_five_named_characters_and_fallback()
        {
            Assert.Equal(CharacterKind.David, CharacterArt.ResolveCharacter("David Mercer"));
            Assert.Equal(CharacterKind.Clara, CharacterArt.ResolveCharacter("Clara Mercer"));
            Assert.Equal(CharacterKind.Milo, CharacterArt.ResolveCharacter("Milo Mercer"));
            Assert.Equal(CharacterKind.Elias, CharacterArt.ResolveCharacter("Elias Vance"));
            Assert.Equal(CharacterKind.Nora, CharacterArt.ResolveCharacter("Nora Hale"));
            Assert.Equal(CharacterKind.Other, CharacterArt.ResolveCharacter("County Driver"));
        }

        [Fact]
        public void Clothing_tier_follows_seasons_and_first_frost()
        {
            Assert.Equal(ClothingTier.WinterHeavy, CharacterArt.ClothingForDay(1));
            Assert.Equal(ClothingTier.WinterHeavy, CharacterArt.ClothingForDay(20));
            Assert.Equal(ClothingTier.Layered, CharacterArt.ClothingForDay(21));
            Assert.Equal(ClothingTier.Layered, CharacterArt.ClothingForDay(45));
            Assert.Equal(ClothingTier.SummerLight, CharacterArt.ClothingForDay(46));
            Assert.Equal(ClothingTier.SummerLight, CharacterArt.ClothingForDay(70));
            Assert.Equal(ClothingTier.Layered, CharacterArt.ClothingForDay(71));
            Assert.Equal(ClothingTier.Layered, CharacterArt.ClothingForDay(85));
            Assert.Equal(ClothingTier.WinterHeavy, CharacterArt.ClothingForDay(86));
            Assert.Equal(ClothingTier.WinterHeavy, CharacterArt.ClothingForDay(95));
        }

        [Fact]
        public void Map_placement_populates_character_and_condition_cues()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.State.Survivors[0].Injury = 40;
            sim.State.Survivors[1].Cold = 60;
            sim.State.Survivors[2].Morale = 30;

            MapPlacement placement = CampSceneLayout.Place(sim.State);
            Assert.Equal(3, placement.People.Count);
            Assert.Equal(CharacterKind.David, placement.People[0].Character);
            Assert.True(placement.People[0].Injured);
            Assert.Equal(CharacterKind.Clara, placement.People[1].Character);
            Assert.True(placement.People[1].Cold);
            Assert.Equal(CharacterKind.Milo, placement.People[2].Character);
            Assert.True(placement.People[2].Tired);
        }
    }
}
