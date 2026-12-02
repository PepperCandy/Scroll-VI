using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VillageScroll
{
    [Serializable]
    public sealed class VillageLocation
    {
        public string name;
        public Sprite icon;
        [Tooltip("Optional: your own TMP label placed over this location on the map.")]
        public TMP_Text occupantsLabel;
        public VillageLocation(string name) { this.name = name; }
    }
    public sealed class VillageController : MonoBehaviour
    {
        [Header("Characters: Size is the character count")]
        public List<VillagerConfig> villagers = new List<VillagerConfig> {
            new VillagerConfig("Ada", 2), new VillagerConfig("Bram", 3),
            new VillagerConfig("Cora", 4), new VillagerConfig("Dale", 5)
        };
        [Header("Affection, thresholds and inclusive dice range")]
        public VillageRules rules = new VillageRules();

        [Header("Your manually created UI")]
        public ScrollRect scrollView;
        public TMP_Text dayHeaderPrefab;
        public VillageEventView eventPrefab;
        [Tooltip("Optional text outside Content, e.g. 'Click to read the next day'.")]
        public TMP_Text statusText;
        [Tooltip("Optional current day label outside the scrolling history.")]
        public TMP_Text currentDayLabel;

        [Header("Story data and cipher")]
        [Tooltip("Optional. Leave empty to use the built-in 36 templates.")]
        public VillageEventLibrary eventLibrary;
        [Tooltip("Optional. Until your friend's encoder is connected, dialogue stays in English.")]
        public DialogueEncoder dialogueEncoder;

        [Header("Nine locations: row then column")]
        public VillageLocation[] locations = {
            new VillageLocation("Windmill"), new VillageLocation("Woodland"), new VillageLocation("Orchard"),
            new VillageLocation("Stream"), new VillageLocation("Bell Tower"), new VillageLocation("Houses"),
            new VillageLocation("Rice Field"), new VillageLocation("Roses"), new VillageLocation("Pasture")
        };

        [Header("Presentation timing")]
        [Min(0)] public float headerPause = 0.3f;
        [Min(0.01f)] public float fadeSeconds = 0.65f;
        [Min(0)] public float eventPause = 0.4f;
        public bool followNewEvents = true;
        [TextArea] public string quietDayText = "The village is quiet today.";

        [Header("Testing")]
        public bool useFixedSeed;
        public int seed = 12345;
        public bool logEncounters;

        public VillageSimulation Simulation { get; private set; }
        public bool IsPresenting { get; private set; }
        public int UsedSeed { get; private set; }
        public string Error { get; private set; }

        private bool ready, following, layoutDirty;
        private int lastAdvanceFrame = -1;
        private float elapsed, activeLead, activeFade, activeGap;
        private VillageEventLibrary activeLibrary, ownedLibrary;
        private DialogueEncoder activeEncoder;
        private readonly List<GameObject> historyObjects = new List<GameObject>();
        private readonly List<VillageEventView> pendingRows = new List<VillageEventView>();

        private sealed class PreparedEntry
        {
            public string Text;
            public Sprite Icon;
        }

        private void Start() { RestartGame(); }

        public void NextDay() { TryNextDay(); }

        public bool TryNextDay()
        {
            if (!isActiveAndEnabled || !ready || IsPresenting || lastAdvanceFrame == Time.frameCount) return false;
            lastAdvanceFrame = Time.frameCount;
            try
            {
                // Resolve every event before presenting: all locations use the same end-of-day snapshot.
                DayResult result = Simulation.NextDay();
                var prepared = new List<PreparedEntry>();
                foreach (var e in result.Events)
                {
                    string a = Simulation.Villagers[e.A].Name, b = Simulation.Villagers[e.B].Name;
                    prepared.Add(new PreparedEntry {
                        Text = activeLibrary.Render(e, a, b, Encode), Icon = locations[e.Position.Index].icon
                    });
                    if (logEncounters)
                        Debug.Log(string.Format("Day {0} {1}: {2}->{3} {4}->{5}, {3}->{2} {6}->{7}; n={8}, raw=({9},{10}), {11}/{12}, {13}",
                            result.Day, e.Position, a, b, e.BeforeAB, e.AfterAB, e.BeforeBA, e.AfterBA,
                            e.Dice, e.RawDeltaAB, e.RawDeltaBA, e.LevelAB, e.LevelBA, e.Pattern), this);
                }
                if (prepared.Count == 0) prepared.Add(new PreparedEntry { Text = quietDayText ?? "" });

                // These are copies of YOUR prefabs. No Canvas, layouts, graphics, or styles are built in code.
                TMP_Text header = Instantiate(dayHeaderPrefab, scrollView.content, false);
                header.gameObject.SetActive(true);
                header.richText = false;
                header.raycastTarget = false;
                header.text = "Day " + result.Day;
                historyObjects.Add(header.gameObject);
                pendingRows.Clear();
                foreach (var entry in prepared)
                {
                    VillageEventView row = Instantiate(eventPrefab, scrollView.content, false);
                    historyObjects.Add(row.gameObject);
                    row.Bind(entry.Text, entry.Icon);
                    row.gameObject.SetActive(false); // Not in the layout until its turn to appear.
                    pendingRows.Add(row);
                }
                activeLead = Mathf.Max(0, headerPause);
                activeFade = Mathf.Max(0.01f, fadeSeconds);
                activeGap = Mathf.Max(0, eventPause);
                elapsed = 0;
                IsPresenting = true;
                following = followNewEvents;
                layoutDirty = true;
                UpdateMapLabels();
                SetStatus("The day's events are unfolding...");
                return true;
            }
            catch (Exception ex) { Fail(ex); return false; }
        }

        private void Update()
        {
            if (!IsPresenting || !ready) return;
            elapsed += Time.unscaledDeltaTime;
            for (int i = 0; i < pendingRows.Count; i++)
            {
                float start = activeLead + i * (activeFade + activeGap);
                if (elapsed < start) break;
                VillageEventView row = pendingRows[i];
                if (!row.gameObject.activeSelf) { row.gameObject.SetActive(true); layoutDirty = true; }
                row.SetOpacity((elapsed - start) / activeFade);
            }
            float end = activeLead + (pendingRows.Count - 1) * (activeFade + activeGap) + activeFade;
            if (elapsed >= end)
            {
                IsPresenting = false;
                pendingRows.Clear();
                SetStatus("Click to read the next day. Scroll to compare earlier days.");
            }
        }

        private void LateUpdate()
        {
            if (!layoutDirty || scrollView == null || scrollView.content == null) return;
            layoutDirty = false;
            // Width and preferred height must be resolved before scrolling to the latest paragraph.
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollView.content);
            Canvas.ForceUpdateCanvases();
            if (following && followNewEvents)
            {
                scrollView.StopMovement();
                scrollView.verticalNormalizedPosition = 0f;
            }
        }

        public void StopFollowing() { following = false; }

        public void RestartGame()
        {
            ready = false; IsPresenting = false; Error = null;
            lastAdvanceFrame = Time.frameCount;
            try
            {
                ValidateBindings();
                VillageEventLibrary candidate = eventLibrary;
                if (candidate == null)
                {
                    if (ownedLibrary == null) ownedLibrary = ScriptableObject.CreateInstance<VillageEventLibrary>();
                    candidate = ownedLibrary;
                }
                string error = candidate.ValidateLibrary();
                if (error != null) throw new InvalidOperationException(error);
                UsedSeed = useFixedSeed ? seed : Guid.NewGuid().GetHashCode();
                var simulation = new VillageSimulation(villagers, rules, UsedSeed);

                foreach (var obj in historyObjects)
                    if (obj != null) { obj.SetActive(false); Destroy(obj); }
                historyObjects.Clear(); pendingRows.Clear();
                Simulation = simulation;
                activeLibrary = candidate; activeEncoder = dialogueEncoder;
                following = false; layoutDirty = true; ready = true;
                scrollView.StopMovement();
                scrollView.verticalNormalizedPosition = 1f;
                UpdateMapLabels();
                SetStatus("Click to read Day 1.");
            }
            catch (Exception ex) { Fail(ex); }
        }

        private void ValidateBindings()
        {
            if (scrollView == null || scrollView.content == null)
                throw new InvalidOperationException("Assign Scroll View, and assign its Content RectTransform.");
            if (dayHeaderPrefab == null) throw new InvalidOperationException("Assign your Day Header prefab.");
            if (eventPrefab == null) throw new InvalidOperationException("Assign your Event Row prefab.");
            string error = eventPrefab.ValidateReferences();
            if (error != null) throw new InvalidOperationException(error);
            if (locations == null || locations.Length != 9) throw new InvalidOperationException("Locations must have exactly 9 slots.");
            foreach (var location in locations)
                if (location == null) throw new InvalidOperationException("A location slot is empty.");
        }

        private void UpdateMapLabels()
        {
            if (currentDayLabel != null) currentDayLabel.text = "Day " + Simulation.Day;
            for (int i = 0; i < locations.Length; i++)
            {
                if (locations[i].occupantsLabel == null) continue;
                var names = new List<string>();
                foreach (var v in Simulation.Villagers)
                    if (v.Position.Index == i) names.Add(v.Name);
                locations[i].occupantsLabel.richText = false;
                locations[i].occupantsLabel.text = string.Join("\n", names.ToArray());
            }
        }
        private string Encode(string text) { return activeEncoder == null ? text : activeEncoder.Encode(text); }
        private void SetStatus(string message) { if (statusText != null) statusText.text = message; }
        private void Fail(Exception ex)
        {
            ready = false; IsPresenting = false; Error = ex.Message;
            SetStatus("Check configuration: " + Error);
            Debug.LogException(ex, this);
        }
        private void OnDestroy()
        {
            if (ownedLibrary != null) Destroy(ownedLibrary);
            foreach (var obj in historyObjects) if (obj != null) Destroy(obj);
        }
    }
}
