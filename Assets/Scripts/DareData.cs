using UnityEngine;

/// <summary>
/// Level metadata and the text of every dare. Dare N matches Resources/DARES/LEVEL x/NNN.jpg.
/// </summary>
public static class DareData
{
    public struct Level
    {
        public string title;
        public int stars;
        public string timeLabel;
        public int seconds;
        public Color color;
        public string goal;
    }

    public static readonly Level[] Levels =
    {
        new Level { title = "ICEBREAKER", stars = 1, timeLabel = "15–30 sec", seconds = 30,
            color = new Color32(57, 217, 138, 255), goal = "Get comfortable and get the audience laughing." },
        new Level { title = "FUNNY & ENTERTAINING", stars = 2, timeLabel = "30–45 sec", seconds = 45,
            color = new Color32(79, 163, 255, 255), goal = "Confidence, quick thinking and creativity." },
        new Level { title = "CONFIDENCE & SOCIAL", stars = 3, timeLabel = "45–60 sec", seconds = 60,
            color = new Color32(255, 210, 63, 255), goal = "Spontaneity and audience engagement." },
        new Level { title = "PERFORMANCE & CREATIVITY", stars = 4, timeLabel = "60–90 sec", seconds = 90,
            color = new Color32(255, 140, 26, 255), goal = "Creativity, memory and performance skills." },
        new Level { title = "ULTIMATE CHALLENGE", stars = 5, timeLabel = "90–120 sec", seconds = 120,
            color = new Color32(255, 64, 64, 255), goal = "The final level. Make it memorable." },
    };

    /// <summary>1-based level from a scene name like "LEVEL 3"; 0 if not a level scene.</summary>
    public static int LevelFromName(string sceneName)
    {
        if (sceneName.StartsWith("LEVEL ") && int.TryParse(sceneName.Substring(6), out int n)) return n;
        return 0;
    }

    public static string Text(int dareNumber)
    {
        return dareNumber >= 1 && dareNumber <= Dares.Length ? Dares[dareNumber - 1] : "";
    }

    static readonly string[] Dares =
    {
        // LEVEL 1 — ICEBREAKER
        "Introduce yourself like you're a Bollywood superstar.",
        "Say your name backwards three times.",
        "Dance without moving your feet for 15 seconds.",
        "Pretend you're taking a selfie with an invisible celebrity.",
        "Act like a robot for 20 seconds.",
        "Say \"I am the king/queen of this college\" in three different emotions.",
        "Walk like a penguin for 15 seconds.",
        "Sing \"Happy Birthday\" in a cartoon voice.",
        "Give a motivational speech to your shoes.",
        "Pretend you're a news reporter covering your college fest.",
        "Make three funny facial expressions.",
        "Say the alphabet backwards as far as you can in 20 seconds.",
        "Imitate your favourite cartoon character.",
        "Act like you're walking on the moon.",
        "Introduce your friend like a WWE superstar.",
        "Say \"Kaccha Papad Pakka Papad\" five times quickly.",
        "Pretend your phone has only 1% battery remaining.",
        "Act like you're laughing without making any sound.",
        "Describe yourself using only three words.",
        "Make an imaginary phone call to an alien.",
        // LEVEL 2 — FUNNY & ENTERTAINING
        "Perform a dramatic Bollywood-style entry with imaginary background music.",
        "Propose marriage to a chair in the most dramatic way possible.",
        "Give a 30-second advertisement for an invisible product.",
        "Act like a strict professor conducting a surprise test.",
        "Dance like you're at a wedding where nobody knows you.",
        "Pretend you're a cricket commentator describing someone drinking water.",
        "Imitate three different animals in 30 seconds.",
        "Act like you're meeting your favourite celebrity for the first time.",
        "Sing a nursery rhyme in a sad Bollywood style.",
        "Pretend you're a villain explaining your plan to steal all the samosas from the canteen.",
        "Give a dramatic farewell speech to your water bottle.",
        "Act like you're stuck in slow motion for 30 seconds.",
        "Make up a rap using the words \"college,\" \"attendance,\" and \"canteen.\"",
        "Pretend you're a YouTuber reviewing your college classroom.",
        "Act like you're trying to convince your parents to let you go on a trip.",
        "Perform your best victory celebration after winning an imaginary cricket match.",
        "Give a weather report predicting a rain of assignments.",
        "Pretend you're a fashion influencer reviewing your own outfit.",
        "Explain how to make Maggi without using the words \"Maggi,\" \"noodles,\" or \"cook.\"",
        "Perform a 30-second dance using only your hands.",
        // LEVEL 3 — CONFIDENCE & SOCIAL
        "Convince the audience that attending an 8 AM lecture is the best thing in the world.",
        "Deliver a 45-second motivational speech about why Mondays are amazing.",
        "Perform a Bollywood scene using only English dialogues.",
        "Challenge a willing volunteer to a 20-second dance battle.",
        "Act like a professor explaining why students deserve 100% attendance automatically.",
        "Create a funny advertisement for your college canteen.",
        "Give a TED Talk about why sleeping during lectures should be considered a talent.",
        "Sing a popular song while replacing every fourth word with \"samosa.\"",
        "Convince a volunteer that you're a time traveller from the year 2050.",
        "Act out an imaginary argument between your brain and your alarm clock.",
        "Perform a one-minute stand-up comedy routine about college life.",
        "Explain social media to someone pretending to be from the 1800s.",
        "Recreate a famous movie scene without using the original dialogues.",
        "Perform a funny interview where you play both interviewer and celebrity.",
        "Invent a new college subject and explain why everyone should study it.",
        "Speak continuously for 45 seconds without using the words \"I,\" \"me,\" or \"my.\"",
        "Convince the audience that your backpack is a revolutionary invention.",
        "Create a short rap about examination stress.",
        "Perform a dramatic breakup scene with an imaginary Wi-Fi connection.",
        "Tell a funny story using five random words given by the event host.",
        // LEVEL 4 — PERFORMANCE & CREATIVITY
        "Perform a one-minute stand-up comedy act about college professors without naming or insulting anyone.",
        "Sing the chorus of a song in three different musical styles.",
        "Deliver a dramatic villain monologue about the disappearance of your lunchbox.",
        "Perform a dance incorporating five random movements announced by the host.",
        "Give a convincing sales pitch for a pen that doesn't write.",
        "Recreate an entire Bollywood movie storyline in 60 seconds.",
        "Act like five different college personalities in one minute.",
        "Perform a 60-second rap using five random words selected by the audience.",
        "Explain a complicated scientific concept using only simple words and gestures.",
        "Act out an emotional reunion between a student and their lost ID card.",
        "Give a passionate speech arguing that exams should be replaced with video games.",
        "Perform a 60-second comedy scene without speaking a single word.",
        "Become a sports commentator describing a dramatic race between two imaginary snails.",
        "Tell a complete story using only ten sentences, with a different emotion in each sentence.",
        "Perform a short musical using three random objects suggested by the host.",
        "Deliver a motivational speech while the host interrupts you with five random words you must incorporate.",
        "Act as a news anchor reporting five ridiculous breaking-news headlines given by the host.",
        "Create a 60-second advertisement for an imaginary app that solves the attendance problem.",
        "Perform a dramatic courtroom scene defending a student accused of stealing the last canteen samosa.",
        "Recreate a famous movie scene in three genres: comedy, horror, and romance.",
        // LEVEL 5 — ULTIMATE CHALLENGE
        "Perform a two-minute stand-up comedy routine using three topics randomly selected by the audience.",
        "Create an original rap about college life using seven random words provided by the host.",
        "Perform a complete Bollywood scene alone, playing at least four different characters.",
        "Deliver a motivational speech while switching emotions every 15 seconds as directed by the host.",
        "Participate in a 90-second dance challenge where the host changes the dance style every 20 seconds.",
        "Create a convincing advertisement for the world's most useless invention.",
        "Recreate a famous movie storyline as if it were a college placement interview.",
        "Deliver a two-minute TED Talk on a ridiculous topic chosen by the audience.",
        "Perform a comedy skit involving a strict professor, a sleepy student, and a confused principal, playing all three characters.",
        "Sing the same short song in five different styles: classical, rock, rap, sad, and romantic.",
        "Improvise a story using ten random words in the exact order given by the host.",
        "Act as a news anchor reporting an alien invasion at your college while maintaining a serious expression.",
        "Perform a two-minute comedy performance without using any words.",
        "Create a movie trailer for an imaginary film titled \"The Last Attendance.\"",
        "Convince the audience that you're a superhero whose only power is completing assignments at the last minute.",
        "Perform a courtroom drama where you defend Monday mornings against accusations of ruining student life.",
        "Deliver a speech about college life while incorporating a random word shouted by the host every 10 seconds.",
        "Perform an entire imaginary reality-show audition, including singing, dancing, and a dramatic introduction.",
        "Create and perform a one-minute original comedy song about surviving college examinations.",
        "FINAL BOSS DARE: Perform a two-minute act combining singing, dancing, acting, comedy, and an unexpected plot twist.",
    };
}
