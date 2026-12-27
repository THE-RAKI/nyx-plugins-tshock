namespace Nyx.TShock.Tests;

public sealed class PluginEventTests
{
    private const string CountTag = "91D2AA07C3B84E5F";

    [Fact]
    public void An_event_carries_the_count_tag_and_only_what_it_has() =>
        new PluginEvent("player-joined") { Player = "Big Tim" }
            .Line(CountTag)
            .ShouldBe($$"""nyx {{CountTag}} event {"v":1,"event":"player-joined","player":"Big Tim"}""");

    [Fact]
    public void A_player_who_is_logged_in_comes_with_their_account() =>
        new PluginEvent("player-left") { Player = "Big Tim", Account = "anton \"a\"" }
            .Line(CountTag)
            .ShouldBe(
                $$"""nyx {{CountTag}} event {"v":1,"event":"player-left","player":"Big Tim","account":"anton \u0022a\u0022"}"""
            );

    [Fact]
    public void An_item_comes_with_the_games_name_the_shown_one_and_how_many() =>
        new PluginEvent("player-item")
        {
            Player = "Moss",
            Item = "TerraBlade",
            Name = "Terra Blade",
            Count = 2,
        }
            .Line(CountTag)
            .ShouldBe(
                $$"""nyx {{CountTag}} event {"v":1,"event":"player-item","player":"Moss","item":"TerraBlade","name":"Terra Blade","count":2}"""
            );

    [Fact]
    public void What_a_player_writes_stays_one_plain_line() =>
        new PluginEvent("chat") { Player = "a\"b", Detail = "hi\nnyx online Ż" }
            .Line(CountTag)
            .ShouldBe(
                $$"""nyx {{CountTag}} event {"v":1,"event":"chat","player":"a\u0022b","detail":"hi\nnyx online \u017B"}"""
            );
}
