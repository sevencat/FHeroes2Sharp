using FHeroes2.Game.Maps;
using FHeroes2.UI.Dialogs;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.UI.Tests;

/// <summary>
/// Layout and helper tests of <see cref="ScenarioSelectionDialog"/> (M2.7b): the offsets of
/// dialog_selectscenario.cpp:58-91, <c>GetCenteredTextXCoordinate</c> (259-263) and
/// <c>GetInitialMapId</c> (244-257).
/// </summary>
public sealed class ScenarioSelectionTests
{
    [Fact]
    public void Constants_MatchDialogSelectScenarioEnum()
    {
        // MAP LIST (dialog_selectscenario.cpp:61-70).
        Assert.Equal(48, ScenarioSelectionDialog.ScenarioListCountPlayersOffsetX);
        Assert.Equal(67, ScenarioSelectionDialog.ScenarioListMapSizeOffsetX);
        Assert.Equal(86, ScenarioSelectionDialog.ScenarioListMapTypeOffsetX);
        Assert.Equal(104, ScenarioSelectionDialog.ScenarioListMapNameOffsetX);
        Assert.Equal(160, ScenarioSelectionDialog.ScenarioListMapNameWidth);
        Assert.Equal(266, ScenarioSelectionDialog.ScenarioListVictoryConditionOffsetX);
        Assert.Equal(285, ScenarioSelectionDialog.ScenarioListLossConditionOffsetX);
        Assert.Equal(57, ScenarioSelectionDialog.ScenarioListRowOffsetY);
        Assert.Equal(175, ScenarioSelectionDialog.ScenarioListColumnHeight);
        Assert.Equal(4, ScenarioSelectionDialog.MapListRowSpacingY);

        // SELECTED (dialog_selectscenario.cpp:72-87).
        Assert.Equal(45, ScenarioSelectionDialog.SelectedScenarioCountPlayersOffsetX);
        Assert.Equal(64, ScenarioSelectionDialog.SelectedScenarioMapSizeOffsetX);
        Assert.Equal(83, ScenarioSelectionDialog.SelectedScenarioMapTypeOffsetX);
        Assert.Equal(108, ScenarioSelectionDialog.SelectedScenarioMapNameOffsetX);
        Assert.Equal(276, ScenarioSelectionDialog.SelectedScenarioVictoryConditionOffsetX);
        Assert.Equal(295, ScenarioSelectionDialog.SelectedScenarioLossConditionOffsetX);
        Assert.Equal(220, ScenarioSelectionDialog.SelectedScenarioDifficultyOffsetX);
        Assert.Equal(293, ScenarioSelectionDialog.SelectedScenarioDifficultyOffsetY);
        Assert.Equal(114, ScenarioSelectionDialog.SelectedScenarioDifficultyWidth);
        Assert.Equal(20, ScenarioSelectionDialog.SelectedScenarioDifficultyHeight);
        Assert.Equal(42, ScenarioSelectionDialog.SelectedScenarioDescriptionOffsetX);
        Assert.Equal(318, ScenarioSelectionDialog.SelectedScenarioDescriptionOffsetY);
        Assert.Equal(292, ScenarioSelectionDialog.SelectedScenarioDescriptionBoxWidth);
        Assert.Equal(90, ScenarioSelectionDialog.SelectedScenarioDescriptionHeight);
        Assert.Equal(265, ScenarioSelectionDialog.SelectedScenarioGeneralOffsetY);

        // COMMON (dialog_selectscenario.cpp:89-90).
        Assert.Equal(18, ScenarioSelectionDialog.IconSize);
        Assert.Equal(23, ScenarioSelectionDialog.MapSizeButtonOffsetY);
    }

    [Fact]
    public void CenteredTextXCoordinate_FollowsTheReferenceFormula()
    {
        // dialog_selectscenario.cpp:259-263: start + ( areaWidth > textWidth ? ( areaWidth - textWidth ) / 2 : 0 ).
        Assert.Equal(100 + 40, ScenarioSelectionDialog.GetCenteredTextXCoordinate(100, 160, 80));
        Assert.Equal(100 + 0, ScenarioSelectionDialog.GetCenteredTextXCoordinate(100, 160, 200));
        Assert.Equal(100 + 0, ScenarioSelectionDialog.GetCenteredTextXCoordinate(100, 160, 160));
        Assert.Equal(0 + 0, ScenarioSelectionDialog.GetCenteredTextXCoordinate(0, 10, 11));
    }

    [Fact]
    public void InitialMapId_FindsTheCurrentMapByNameAndFileName()
    {
        // dialog_selectscenario.cpp:244-257: name AND filename must match; the default settings
        // map (empty strings) matches nothing and yields 0.
        var maps = new List<FileInfo>
        {
            new() { Name = "Alpha", Filename = "maps/alpha.mp2" },
            new() { Name = "Beta", Filename = "maps/beta.mp2" },
            new() { Name = "Beta", Filename = "maps/other.mp2" },
        };

        Assert.Equal(0, ScenarioSelectionDialog.GetInitialMapId(maps, new FileInfo()));
        Assert.Equal(1, ScenarioSelectionDialog.GetInitialMapId(maps, new FileInfo { Name = "Beta", Filename = "maps/beta.mp2" }));
        Assert.Equal(0, ScenarioSelectionDialog.GetInitialMapId(maps, new FileInfo { Name = "Beta", Filename = "maps/BETA.mp2" }));
        Assert.Equal(0, ScenarioSelectionDialog.GetInitialMapId([], new FileInfo()));
    }

    [Fact]
    public void MapSizeValues_MatchMapsH()
    {
        // maps.h:48-55.
        Assert.Equal(0, (int)MapSize.ZERO);
        Assert.Equal(36, (int)MapSize.SMALL);
        Assert.Equal(72, (int)MapSize.MEDIUM);
        Assert.Equal(108, (int)MapSize.LARGE);
        Assert.Equal(144, (int)MapSize.XLARGE);
    }
}
