using System;

// Generated from the English "Till You Come Home" bank. Each row has six alternatives,
// in the same order as the text file. No Resources or external file loading required.
public static class ScrollPoem
{
    public const int Count = 362797056; // 6^11, within Int32.
    static readonly string[][] Options =
    {
        // 1  HOME
        new string[]
        {
            "a land far away",
            "a land of rare beauty",
            "an ever-changing land",
            "a land of mystery",
            "a land out of a dream",
            "a land few can name",
        },
        // 2  SCENE
        new string[]
        {
            "green hills rise and fall like waves",
            "the woods flicker with fireflies",
            "blue jellyfish drift through a sea as clear as glass",
            "fields of golden wheat look as though they’ve been painted in oils",
            "the plains stretch as far as the eye can see",
            "great trees hang upside down in the sky",
        },
        // 3  RITUAL
        new string[]
        {
            "sit on a hilltop and sing, and the seasons turn with my song.",
            "play a bright tune on my little flute, and the birds in the woods sing along.",
            "pray in the dawn mist to the sound of a distant bell.",
            "trail my fingers through a clear stream. When the ripples die away, you smile up at me.",
            "coax shimmering butterflies to dance around my fingertips. Each one brings me a sweet dream.",
            "feed the goats golden apples. They give me gleaming red carrots in return.",
        },
        // 4  SEASON
        new string[]
        {
            "All the golden sweetness of autumn ripens in the apples.",
            "Only at this time of year does the tide hold a thousand moons.",
            "The season dips its brush in blue and paints a river.",
            "The great flowers fall whole, just as they reach full bloom.",
            "Sunlight pours through wings of stained glass. It is the season when butterflies die.",
            "At this time of year, silver unicorns come to bless us.",
        },
        // 5  WINTER
        new string[]
        {
            "Once more the earth is white with snow.",
            "Winter comes again to the sound of bells.",
            "Snowflakes fly straight up into the sky like silver-white butterflies.",
            "How still this winter is.",
            "Winter lulls the world into a sweet dream.",
            "The white clouds crumble, and the pieces dance down as snow.",
        },
        // 6  WISH
        new string[]
        {
            "Will the one I wait for come home in the spring?",
            "Will the birds bring me word of you?",
            "With each passing year I miss you more.",
            "On New Year’s Day I make a wish. Let this be the year you come home.",
            "With each turn of the seasons, your face grows a little fainter in my memory.",
            "Yet my longing for you is one long summer, forever in bloom.",
        },
        // 7  DISTANCE
        new string[]
        {
            "The path winds on and on. My gaze lingers where the grass meets the sky.",
            "I watch the road for your return until billows of rose-colored cloud hide it from view.",
            "Great white scoops of cloud rise behind the hills. Is that where you are, at the ice cream factory?",
            "If I turned into a bird, could I fly over all the jagged peaks between us?",
            "Can a brimming glass of wine bring you back to me, if only in a vision?",
            "My arms are full of roses. How am I to send them to you, so far away?",
        },
        // 8  IMAGE
        new string[]
        {
            "Smoke from the cooking fires curls into the soft glow of dusk. In the last light of the sun, my heart sways with the flowers and the grass. If only the evening breeze would carry my longing to you.",
            "The orchard glows in the mist, each fruit a little setting sun. How I wish you were here to taste that sweetness with me.",
            "The moment an apple is picked, it turns into a silver moon and floats up into the sky.",
            "Sunlight flows like a clear river, on and on, never to return.",
            "Even my carrier pigeon cannot spread its wings. A thousand threads of longing weigh it down.",
            "The dew on the petals hardens into diamonds. They say these are the flowers’ tears.",
        },
        // 9  NIGHT
        new string[]
        {
            "Will the one I wait for come home when the moon rises?",
            "Flowers in the mirror, the moon on the water, and there you are again.",
            "Only the stars know how much I miss you.",
            "I’ve dreamed a thousand dreams of you, and not one has come true.",
            "On nights when I can’t sleep, I write poems about you.",
            "Tears blur my sight. As I wake, you fade away.",
        },
        // 10  SPRING
        new string[]
        {
            "Spring comes round again, and the ice and snow melt away.",
            "Once again the season is full of promise.",
            "It is late spring again. The grass is deep and the trees are in full leaf.",
            "Once more, everything begins to grow.",
            "It’s another spring day, and the air shimmers with visions.",
            "Spring comes again to a world in ruins.",
        },
        // 11  ENDING
        new string[]
        {
            "A flock of snow-white sheep drifts across the sky. I snatch my straw hat out of the wind and set off down a road alive with spring, the notes of my flute flying on ahead. I don’t know where you are, but I love the very roads you’ve walked. I believe we’ll meet again one day.",
            "A sea of roses rises and falls. Someone comes toward me, parting the waves. It’s you.",
            "I lay down the weight of my longing and slip away like a stream, bound for places I’ve never been. You can come home now. I’m no longer here.",
            "Another year of waiting stretches before me, with no end in sight. I love you as much as ever.",
            "I have a new job this year. I’m a witch. Let’s see if my crystal ball can tell me where you are.",
            "The sun falls out of the sky. We’re together at last, you and I, turning to ash.",
        },
    };

    // Select uniformly without retry loops, excluding the poem currently on screen.
    public static int Next(Random rng, int previous)
    {
        if (rng == null) throw new ArgumentNullException(nameof(rng));
        if (previous < 0 || previous >= Count) return rng.Next(Count);
        int id = rng.Next(Count - 1);
        return id < previous ? id : id + 1;
    }

    // A base-six digit selects one entry per slot. Zero reproduces the original poem.
    public static string[] Read(int id)
    {
        if (id < 0 || id >= Count) throw new ArgumentOutOfRangeException(nameof(id));
        var w = new string[12];
        for (int i = 1; i <= 11; ++i)
        {
            w[i] = Options[i - 1][id % 6];
            id /= 6;
        }
        return new string[]
        {
            "I come from " + w[1] + ", where " + w[2] + ". I often " + w[3] + " " +
                w[4] + " " + w[5] + " " + w[6],
            w[7] + " " + w[8] + " " + w[9],
            w[10] + " " + w[11]
        };
    }
}
