namespace Nyx.TShock.Tests;

public sealed class WatchedItemsTests
{
    private const int Diamond = 182;

    private const int TerraBlade = 757;

    [Theory]
    [InlineData("182", "182")]
    [InlineData("Diamond", "Diamond")]
    [InlineData("diamond", "Diamond")]
    public void An_item_is_reported_as_it_was_asked_for(string asked, string reported)
    {
        WatchedItems watched = new([asked]);

        watched.Count.ShouldBe(1);
        watched.IdsOf(Diamond).ShouldBe([reported]);
    }

    [Fact]
    public void One_asked_for_by_number_and_by_name_is_reported_as_both()
    {
        WatchedItems watched = new(["182", "Diamond", "DIAMOND", "TerraBlade"]);

        watched.Count.ShouldBe(2);
        watched.IdsOf(Diamond).ShouldBe(["182", "Diamond"]);
        watched.IdsOf(TerraBlade).ShouldBe(["TerraBlade"]);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("99999999")]
    [InlineData("99999999999999")]
    [InlineData("None")]
    [InlineData("NoSuchThing")]
    public void What_the_game_has_no_item_for_is_left_out(string asked) => new WatchedItems([asked]).Count.ShouldBe(0);

    [Fact]
    public void Asking_the_same_again_changes_nothing_and_asking_the_other_way_does()
    {
        WatchedItems watched = new(["182", "TerraBlade"]);

        watched.Same(new WatchedItems(["terrablade", "182"])).ShouldBeTrue();
        watched.Same(new WatchedItems(["TerraBlade", "Diamond"])).ShouldBeFalse();
    }
}
