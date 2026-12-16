using System.Text;

// One instance per reading. Cipher IDs start at one, with zero reserved for no hover.
// Awards stay earned. An edited or erased letter only wears italics when correct.
public sealed class ScrollGuesses
{
    readonly char[] typed;
    readonly float[] started;
    ulong flashing, lit, celebrated;
    public bool FoldsCase { get; }
    public ulong Confirmed { get; private set; }

    public ScrollGuesses(bool foldsCase)
    {
        FoldsCase = foldsCase;
        int count = FoldsCase ? SymbolGrammar.CaseSize : SymbolGrammar.Count;
        typed = new char[count + 1];
        started = new float[count + 1];
    }

    public char Get(int id) { return typed[id]; }
    public bool Correct(int id)
    {
        if (id < 1 || id >= typed.Length) return false;
        int index = SymbolGrammar.Index(typed[id]);
        if (FoldsCase) index %= SymbolGrammar.CaseSize;
        return index == id - 1;
    }
    public bool Flashing(int id) { return (flashing & (1UL << id)) != 0; }
    public bool Lit(int id) { return (lit & (1UL << id)) != 0; }
    bool Earned(int id) { return (Confirmed & (1UL << id)) != 0; }
    public bool Italic(int id) { return Earned(id) && Correct(id) && !Flashing(id); }

    // Returns the three new letters once, never a count of partially correct guesses.
    // Passing '\0' is Backspace. Multiple rapid batches can pulse independently.
    public string Set(int id, char value, float now)
    {
        if (id < 1 || id >= typed.Length) return null;
        typed[id] = value;
        if (!Correct(id))
        {
            flashing &= ~(1UL << id);
            lit &= ~(1UL << id);
            return null;
        }
        if (Earned(id)) return null;
        int count = 0;
        for (int i = 1; i < typed.Length; i++)
            if (!Earned(i) && Correct(i)) count++;
        if (count < 3) return null;

        var letters = new StringBuilder(9);
        for (int i = 1; i < typed.Length; i++)
        {
            if (Earned(i) || !Correct(i)) continue;
            Confirm(i, now);
            if (letters.Length > 0) letters.Append("   ");
            letters.Append(FoldsCase ? char.ToUpperInvariant(typed[i]) : typed[i]);
        }
        return letters.ToString();
    }

    void Confirm(int id, float now)
    {
        Confirmed |= 1UL << id;
        started[id] = now;
        flashing |= 1UL << id;
        lit |= 1UL << id;
    }

    // Bit i represents cipher i. Only a real, fully answered puzzle wins.
    // A solved page can be revisited without repeatedly dropping the same rose.
    public bool CheckComplete(ulong requiredMask, float now, out bool celebrate)
    {
        celebrate = false;
        if (requiredMask == 0) return false;
        for (int i = 1; i < typed.Length; i++)
            if ((requiredMask & (1UL << i)) != 0 && !Correct(i)) return false;

        celebrate = (requiredMask & ~celebrated) != 0;
        if (celebrate)
        {
            celebrated |= requiredMask;
            // Confirm the final one or two letters even without another full trio.
            for (int i = 1; i < typed.Length; i++)
                if ((requiredMask & (1UL << i)) != 0 && !Earned(i)) Confirm(i, now);
        }
        return true;
    }

    // Notify TMP only when one of the four pulse phases changes.
    public bool Tick(float now, float duration)
    {
        if (flashing == 0) return false;
        ulong oldLit = lit, oldFlashing = flashing;
        for (int i = 1; i < typed.Length; i++)
        {
            if (!Flashing(i)) continue;
            float age = now - started[i];
            if (duration <= 0 || age >= duration)
            {
                flashing &= ~(1UL << i);
                lit &= ~(1UL << i);
            }
            else if (((int)(4f * age / duration) & 1) == 0) lit |= 1UL << i;
            else lit &= ~(1UL << i);
        }
        return oldLit != lit || oldFlashing != flashing;
    }
}
