namespace Nyx.TShock.Tests;

public sealed class ItemGainsTests
{
    private const int Sword = 757;

    [Fact]
    public void What_a_player_came_with_is_no_gain() => Gained(3, 3, 3).ShouldBeEmpty();

    [Fact]
    public void A_gain_counts_once_a_second_look_agrees() => Gained(0, 1, 1, 1).ShouldBe([(2, 1)]);

    [Fact]
    public void Items_picked_up_one_after_another_all_count() => Gained(0, 10, 25, 25).ShouldBe([(2, 10), (3, 15)]);

    [Fact]
    public void A_stack_seen_twice_while_it_moves_is_no_gain() => Gained(20, 40, 20, 20).ShouldBeEmpty();

    [Fact]
    public void A_stack_missing_while_it_moves_is_no_gain() => Gained(20, 0, 20, 20).ShouldBeEmpty();

    [Fact]
    public void An_item_given_away_and_got_back_counts_again() => Gained(1, 0, 0, 1, 1).ShouldBe([(4, 1)]);

    [Fact]
    public void An_item_seen_for_the_first_time_counts()
    {
        ItemGains gains = new(new Dictionary<int, int>());
        gains.Look(new Dictionary<int, int> { [Sword] = 1 }).ShouldBeEmpty();
        gains.Look(new Dictionary<int, int> { [Sword] = 1 }).ShouldBe([(Sword, 1)]);
    }

    private static List<(int Look, int Count)> Gained(int came, params int[] looks)
    {
        ItemGains gains = new(new Dictionary<int, int> { [Sword] = came });
        return
        [
            .. looks.SelectMany(
                (held, look) =>
                    gains.Look(new Dictionary<int, int> { [Sword] = held }).Select(gain => (look + 1, gain.Count))
            ),
        ];
    }
}
