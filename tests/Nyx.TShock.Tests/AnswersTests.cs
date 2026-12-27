namespace Nyx.TShock.Tests;

public sealed class AnswersTests
{
    private const string Tag = "5f0c1a9e2b7d4c83";
    private const string CountTag = "91D2AA07C3B84E5F";

    [Fact]
    public void Owners_come_one_to_a_line_by_name_and_end_with_their_count() =>
        Answers
            .Owners(Tag, ["ruby", "Anton"])
            .ShouldBe([$"nyx {Tag} owner \"Anton\"", $"nyx {Tag} owner \"ruby\"", $"nyx {Tag} owners 2"]);

    [Fact]
    public void No_owners_is_still_an_answer() => Answers.Owners(Tag, []).ShouldBe([$"nyx {Tag} owners 0"]);

    [Fact]
    public void A_player_comes_with_their_account_or_null_when_not_logged_in() =>
        Answers
            .Players(Tag, CountTag, [new("Big Tim", "anton"), new("Moss", null)], 8)
            .ShouldBe([
                $"nyx {Tag} player \"Big Tim\" \"anton\"",
                $"nyx {Tag} player \"Moss\" null",
                $"nyx {Tag} counts {CountTag}",
                $"nyx {Tag} players 2 of 8",
            ]);

    [Fact]
    public void A_count_nobody_asked_for_carries_the_count_tag() =>
        Answers.Online(CountTag, 2, 8).ShouldBe($"nyx {CountTag} online 2 of 8");

    [Fact]
    public void Watching_items_hands_over_the_count_tag_too() =>
        Answers.Watching(Tag, CountTag, 2).ShouldBe([$"nyx {Tag} counts {CountTag}", $"nyx {Tag} watching 2"]);

    [Fact]
    public void A_name_stays_one_plain_line_whatever_it_holds() =>
        Answers
            .Owners(Tag, ["a\"b\nnyx owners 9 Ż"])
            .First()
            .ShouldBe($"nyx {Tag} owner \"a\\u0022b\\nnyx owners 9 \\u017B\"");

    [Fact]
    public void A_failure_carries_the_tag_too() =>
        Answers
            .Failed(Tag, "TShock couldn't read its accounts.")
            .ShouldBe($"nyx {Tag} failed TShock couldn't read its accounts.");

    [Theory]
    [InlineData("5f0c1a9e", true)]
    [InlineData("AbC123xyz0", true)]
    [InlineData("owners", false)]
    [InlineData("5f0c1a9e 2b", false)]
    [InlineData("5f0c1a9e:2b", false)]
    [InlineData("5f0c1a9e2b7d4c835f0c1a9e2b7d4c835f0c1a9e2b7d4c835f0c1a9e2b7d4c83x", false)]
    public void A_tag_is_eight_to_sixty_four_letters_and_digits(string text, bool tag) =>
        Answers.IsTag(text).ShouldBe(tag);
}
