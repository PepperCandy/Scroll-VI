using System.Text;

// One instance per reading. A cipher id is 1..26, not a TMP character index.
// Awards stay earned. An edited or erased letter only wears italics when correct.
public sealed class ScrollGuesses
{
    readonly char[] typed = new char[27];
    readonly bool[] earned = new bool[27];
    readonly float[] started = new float[27];
    int flashing, lit, celebrated;

    public char Get(int id) { return typed[id]; }
    public bool Correct(int id)
    {
        return id >= 1 && id <= 26 && char.ToLowerInvariant(typed[id]) == 'a' + id - 1;
    }
    public bool Flashing(int id) { return (flashing & (1 << id)) != 0; }
    public bool Lit(int id) { return (lit & (1 << id)) != 0; }
    public bool Italic(int id) { return earned[id] && Correct(id) && !Flashing(id); }

    // Returns the three new letters once, never a count of partially correct guesses.
    // Passing '\0' is Backspace. Multiple rapid batches can pulse independently.
    public string Set(int id, char value, float now)
    {
        if (id < 1 || id > 26) return null;
        typed[id] = value;
        if (!Correct(id))
        {
            flashing &= ~(1 << id);
            lit &= ~(1 << id);
            return null;
        }
        if (earned[id]) return null;
        int count = 0;
        for (int i = 1; i <= 26; i++)
            if (!earned[i] && Correct(i)) count++;
        if (count < 3) return null;

        var letters = new StringBuilder(9);
        for (int i = 1; i <= 26; i++)
        {
            if (earned[i] || !Correct(i)) continue;
            Confirm(i, now);
            if (letters.Length > 0) letters.Append("   ");
            letters.Append((char)('A' + i - 1));
        }
        return letters.ToString();
    }

    void Confirm(int id, float now)
    {
        earned[id] = true;
        started[id] = now;
        flashing |= 1 << id;
        lit |= 1 << id;
    }

    // Bit i represents cipher i (1..26). Only a real, fully answered puzzle wins.
    // A solved page can be revisited without repeatedly dropping the same rose.
    public bool CheckComplete(int requiredMask, float now, out bool celebrate)
    {
        celebrate = false;
        if (requiredMask == 0) return false;
        for (int i = 1; i <= 26; i++)
            if ((requiredMask & (1 << i)) != 0 && !Correct(i)) return false;

        celebrate = (requiredMask & ~celebrated) != 0;
        if (celebrate)
        {
            celebrated |= requiredMask;
            // Confirm the final one or two letters even without another full trio.
            for (int i = 1; i <= 26; i++)
                if ((requiredMask & (1 << i)) != 0 && !earned[i]) Confirm(i, now);
        }
        return true;
    }

    // Notify TMP only when one of the four pulse phases changes.
    public bool Tick(float now, float duration)
    {
        if (flashing == 0) return false;
        int oldLit = lit, oldFlashing = flashing;
        for (int i = 1; i <= 26; i++)
        {
            if (!Flashing(i)) continue;
            float age = now - started[i];
            if (duration <= 0 || age >= duration)
            {
                flashing &= ~(1 << i);
                lit &= ~(1 << i);
            }
            else if (((int)(4f * age / duration) & 1) == 0) lit |= 1 << i;
            else lit &= ~(1 << i);
        }
        return oldLit != lit || oldFlashing != flashing;
    }
}
