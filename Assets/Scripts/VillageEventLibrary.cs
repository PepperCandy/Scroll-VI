using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillageScroll
{
    [Serializable]
    public sealed class StoryTemplate
    {
        public BondLevel aToB;
        public BondLevel bToA;
        public ChangePattern pattern;
        [TextArea(3, 6)] public string narration;
        public string dialogue1;
        public string dialogue2;
        public int Index { get { return ((int)aToB * 3 + (int)bToA) * 4 + (int)pattern; } }
    }

    [CreateAssetMenu(fileName = "VillageEvents", menuName = "Village Scroll/Event Library")]
    public sealed class VillageEventLibrary : ScriptableObject
    {
        [Tooltip("{A}/{B}: names. {D1}/{D2}: encoded dialogue. Change only the dialogue fields to change spoken words.")]
        public List<StoryTemplate> templates = CreateDefaults();

        public string Render(Encounter e, string nameA, string nameB, Func<string, string> encode)
        {
            StoryTemplate t = templates.Find(x => x != null && x.Index == e.TemplateIndex);
            if (t == null) throw new InvalidOperationException("Missing story template " + e.TemplateIndex);
            // Replace tokens in one pass: character names cannot accidentally introduce new tokens.
            return System.Text.RegularExpressions.Regex.Replace(t.narration, @"\{(A|B|D1|D2)\}", m => {
                switch (m.Groups[1].Value) {
                    case "A": return nameA;
                    case "B": return nameB;
                    case "D1": return encode(t.dialogue1 ?? "");
                    default: return encode(t.dialogue2 ?? "");
                }
            });
        }

        public string ValidateLibrary()
        {
            if (templates == null || templates.Count != 36) return "The event library needs exactly 36 templates.";
            var keys = new HashSet<int>();
            foreach (var t in templates)
            {
                if (t == null || !Enum.IsDefined(typeof(BondLevel), t.aToB)
                    || !Enum.IsDefined(typeof(BondLevel), t.bToA)
                    || !Enum.IsDefined(typeof(ChangePattern), t.pattern)) return "Invalid story category.";
                if (!keys.Add(t.Index)) return "Duplicate story category " + t.Index;
                if (string.IsNullOrWhiteSpace(t.narration) || !t.narration.Contains("{D1}") || !t.narration.Contains("{D2}"))
                    return "Each narration must include {D1} and {D2}.";
                int count = 0;
                foreach (string line in new[] { t.dialogue1, t.dialogue2 })
                {
                    if (string.IsNullOrWhiteSpace(line)) return "Both dialogue fields need one short utterance.";
                    var words = System.Text.RegularExpressions.Regex.Matches(line, "[A-Za-z]+");
                    count += words.Count;
                    foreach (System.Text.RegularExpressions.Match w in words)
                        if (w.Value.Length > 5) return "A dialogue word exceeds five letters in template " + t.Index;
                }
                if (count > 5) return "More than five spoken words in template " + t.Index;
            }
            return null;
        }

        // In each relationship pair: ++, +-, -+, --. Dialogue totals <= 5 words, each <= 5 letters.
        public static List<StoryTemplate> CreateDefaults()
        {
            var list = new List<StoryTemplate>();
            Add(list, "{A} breaks a loaf and offers half to {B}. \"{D1}\" {B} takes the bread with a small smile. \"{D2}\"", "Have some bread.", "Thank you.");
            Add(list, "{A} finds a hat and holds it up to {B}. \"{D1}\" {B} pushes it into {A}'s hands with a frown. \"{D2}\"", "Your hat?", "Take it.");
            Add(list, "{B} takes a sip from {A}'s bowl. \"{D1}\" {A} pulls the soup away. \"{D2}\"", "Good soup.", "My soup!");
            Add(list, "{A} steps on the corn {B} has laid out. {B} points at it. \"{D1}\" {A} shrugs. \"{D2}\"", "My corn!", "So what?");
            Add(list, "{A} stops beside {B}'s stuck cart. \"{D1}\" {B} nods. \"{D2}\" Together they push it free.", "Your cart?", "Help me.");
            Add(list, "{A} takes a piece of {B}'s bread and smiles. \"{D1}\" {B} covers the rest with a hand. \"{D2}\"", "Good bread.", "Ask first.");
            Add(list, "{B} nudges {A} along the bench. \"{D1}\" {A} frowns but makes room. \"{D2}\" {B} sits down happily.", "Move.", "Sit here.");
            Add(list, "{B} drops {A}'s hat in the mud. {A} snatches it up. \"{D1}\" {B} turns away. \"{D2}\"", "My hat!", "So what?");
            Add(list, "{B} brushes dust off {A}'s lost hat and offers it back. \"{D1}\" {A} accepts it with a shy smile. \"{D2}\"", "Your hat.", "Thank you.");
            Add(list, "{A} points to the rose {B} is carrying. \"{D1}\" {B} offers it. \"{D2}\" {A} takes it without looking up, and {B}'s smile fades.", "One rose?", "For you.");
            Add(list, "{B} opens both arms. \"{D1}\" {A} stiffens. \"{D2}\" {B} hugs {A} with a smile; {A} keeps both arms down.", "A hug?", "Just one.");
            Add(list, "{B} tastes the soup {A} has made and pushes it back. \"{D1}\" {A} pulls the bowl away. \"{D2}\"", "Less salt.", "Then leave.");
            Add(list, "{A} lifts a hat from the path. \"{D1}\" {B} smiles. \"{D2}\" {A} brushes it clean before handing it back.", "Your hat?", "Yes, mine.");
            Add(list, "{A} points at a loose wheel. \"{D1}\" {B} sighs. \"{D2}\" {B} fixes the cart while {A} watches with a pleased smile.", "Fix my cart.", "Fine.");
            Add(list, "{B} puts on {A}'s hat and grins. \"{D1}\" {A} reaches for it, frowning. \"{D2}\"", "Nice hat!", "My hat.");
            Add(list, "{A} offers {B} a bowl. \"{D1}\" {B} waves the soup away. \"{D2}\" {A} turns away with a frown.", "Some soup?", "Go away.");
            Add(list, "{A} breaks a loaf and shares it with {B}. \"{D1}\" {B} accepts the bread with a smile. \"{D2}\"", "Have some bread.", "Thank you.");
            Add(list, "{A} takes {B}'s hands. \"{D1}\" During the dance, {A} steps on {B}'s foot. \"{D2}\" {A} keeps smiling; {B} pulls away.", "Dance with me.", "My foot!");
            Add(list, "{B} takes a spoonful from {A}'s bowl and smiles. \"{D1}\" {A} draws the soup closer. \"{D2}\"", "Good soup.", "Ask first.");
            Add(list, "{B} tips {A}'s soup onto the ground. {A} grabs the empty bowl. \"{D1}\" {B} scowls at it. \"{D2}\"", "My soup!", "Bad soup.");
            Add(list, "{B} returns {A}'s hat with a neat new stitch. \"{D1}\" {A} puts it on and smiles. \"{D2}\"", "Your hat.", "Fits well.");
            Add(list, "{B} gives {A} a rose. {A} beams. \"{D1}\" {A}'s tight grip bends the stem; {B} frowns. \"{D2}\"", "A rose!", "Hold it well.");
            Add(list, "{B} leans against {A} on a crowded bench. \"{D1}\" {A} moves aside, annoyed. \"{D2}\" {B} settles close with a smile.", "Move.", "Sit here.");
            Add(list, "{B} shakes salt over {A}'s soup. \"{D1}\" {A} knocks the hand aside. \"{D2}\" Both stare at the spilled salt.", "More salt?", "Stop that.");
            Add(list, "{B} tastes the soup {A} has brought. \"{D1}\" {A} smiles and fills the bowl again. \"{D2}\"", "Good soup.", "Have more.");
            Add(list, "{A} admires {B}'s hat. \"{D1}\" {B} reluctantly hands it over. \"{D2}\" {A} wears it with a grin while {B} looks away.", "Your hat?", "Take it.");
            Add(list, "{A} brings {B} a warm loaf. \"{D1}\" {B} takes the bread eagerly. \"{D2}\" {A}'s smile fades at the impatient reply.", "Your bread.", "At last.");
            Add(list, "{A} holds out a rose. \"{D1}\" {B} pushes it back. \"{D2}\" {A} lowers the flower, hurt.", "A rose?", "No more.");
            Add(list, "{B} reaches for a hat blown onto a branch. \"{D1}\" {A} catches it and hands it back, smiling. \"{D2}\"", "My hat!", "For you.");
            Add(list, "{A} pulls {B} into a dance. \"{D1}\" {A} laughs, then treads on {B}'s foot. {B} stops with a scowl. \"{D2}\"", "Dance with me.", "My foot!");
            Add(list, "{B} eats the last piece of their bread. \"{D1}\" {A} looks at the empty cloth. \"{D2}\" {B} smiles, missing {A}'s frown.", "Good bread.", "None for me?");
            Add(list, "{A} tries on a new hat for {B}. \"{D1}\" {B} laughs at it. \"{D2}\" {A} snatches it off and turns away.", "My hat?", "You look odd.");
            Add(list, "{A} returns {B}'s coat with the torn sleeve mended. \"{D1}\" {B} runs a hand over the stitches and smiles. \"{D2}\"", "Your coat.", "Good as new.");
            Add(list, "{A} hugs {B} with muddy hands. \"{D1}\" {B} pulls back and points to the marks. \"{D2}\" {A} is still beaming.", "A hug!", "My coat!");
            Add(list, "{B} drinks the last of their shared soup. \"{D1}\" {A} holds out an empty spoon, disappointed. \"{D2}\"", "Good soup.", "Save me some.");
            Add(list, "A vase slips between {A}'s and {B}'s hands and breaks. {A} stares at the pieces. \"{D1}\" {B} points at {A}. \"{D2}\"", "Our vase!", "Your fault.");
            return list;
        }

        private static void Add(List<StoryTemplate> list, string text, string d1, string d2)
        {
            int i = list.Count;
            list.Add(new StoryTemplate { aToB = (BondLevel)(i / 12), bToA = (BondLevel)(i / 4 % 3),
                pattern = (ChangePattern)(i % 4), narration = text, dialogue1 = d1, dialogue2 = d2 });
        }
    }
}
