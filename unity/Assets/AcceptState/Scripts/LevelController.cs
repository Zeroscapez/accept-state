using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AcceptState.Validator;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AcceptState.Game
{
    public class LevelController : MonoBehaviour
    {
        [Tooltip("Which built-in level to load when no Level asset is assigned (1, 2 or 3).")]
        [Range(1, 3)] public int builtInLevel = 1;

        [Tooltip("Optional: a level made with Assets > Create > Accept State > Level.")]
        public LevelDefinition level;

        private LevelValidator _validator;
        private GraphBuilder _graph;
        private RunAnimator _runner;
        private Camera _camera;

        private TextMeshProUGUI _status;
        private TextMeshProUGUI _tape;
        private TextMeshProUGUI _log;
        private TextMeshProUGUI _regexText;
        private TMP_InputField _input;
        private readonly Dictionary<EditorTool, Button> _toolButtons = new Dictionary<EditorTool, Button>();
        private readonly Dictionary<char, Button> _symbolButtons = new Dictionary<char, Button>();
        private readonly List<string> _logLines = new List<string>();

        private readonly List<string> _tiles = new List<string>();
        private RegexNode _regex;

        private AnswerKind Kind => level.answerKind;

        private void Start()
        {
            if (level == null) level = BuiltInLevels.ForNumber(builtInLevel);

            _camera = SetUpCamera();
            SetUpEventSystem();

            _graph = new GameObject("Board").AddComponent<GraphBuilder>();
            _graph.Init(level.alphabet, _camera);
            _graph.Nondeterministic = Kind != AnswerKind.Dfa;
            _graph.ReadOnly = Kind == AnswerKind.Regex;
            _graph.StatusChanged += s => _status.text = s;
            _runner = _graph.gameObject.AddComponent<RunAnimator>();

            var board = new GameObject("BoardInput");
            board.transform.position = new Vector3(0f, 0f, 1f);
            board.AddComponent<BoxCollider2D>().size = new Vector2(400f, 400f);
            board.AddComponent<BoardInput>().graph = _graph;

            BuildUi();

            try
            {
                _validator = level.CreateValidator();
            }
            catch (System.Exception ex)
            {
                Log($"<color=#F25959>Level target error: {ex.Message}</color>");
            }

            if (Kind == AnswerKind.Regex)
            {
                SelectTool(EditorTool.Move);
                _status.text = "Build a regular expression with the tiles on the left. The machine on the board is its ε-NFA.";
                RebuildRegexMachine();
            }
            else
            {
                SelectTool(EditorTool.AddState);
                SelectSymbol(level.alphabet[0]);
                _status.text = Kind == AnswerKind.Nfa
                    ? "Click the board to add states. Any state may have several arrows on a symbol, and ε-moves."
                    : "Click the board to add states. The first state is the start state.";
            }
        }

        private void SelectTool(EditorTool tool)
        {
            _graph.Tool = tool;
            foreach (var kv in _toolButtons) UiFactory.SetSelected(kv.Value, kv.Key == tool);
            if (Kind != AnswerKind.Regex) _status.text = ToolHelp(tool);
        }

        private void SelectSymbol(char a)
        {
            _graph.CurrentSymbol = a;
            foreach (var kv in _symbolButtons) UiFactory.SetSelected(kv.Value, kv.Key == a);
        }

        private void AddTile(string tile)
        {
            if (_runner.IsRunning) return;
            _tiles.Add(tile);
            RebuildRegexMachine();
        }

        private void UndoTile()
        {
            if (_runner.IsRunning || _tiles.Count == 0) return;
            _tiles.RemoveAt(_tiles.Count - 1);
            RebuildRegexMachine();
        }

        private void ClearTiles()
        {
            if (_runner.IsRunning) return;
            _tiles.Clear();
            RebuildRegexMachine();
        }

        private void RebuildRegexMachine()
        {
            string text = string.Concat(_tiles);
            _regexText.text = text.Length == 0 ? "<color=#8C93A3>(empty = ε)</color>" : text;
            _graph.Clear();
            _regex = null;
            try
            {
                _regex = RegexParser.Parse(text);
            }
            catch (System.FormatException)
            {
                _status.text = "Not a complete expression yet (check the brackets and operators).";
                return;
            }

            Nfa nfa = Thompson.Build(_regex, level.alphabet);
            DrawNfa(nfa);
            _status.text = $"Thompson's construction gives an ε-NFA with {nfa.StateCount} states. Drag states to tidy it up.";
        }

        private void DrawNfa(Nfa nfa)
        {
            var depth = new int[nfa.StateCount];
            for (int i = 0; i < depth.Length; i++) depth[i] = -1;
            var adjacency = new List<int>[nfa.StateCount];
            for (int i = 0; i < adjacency.Length; i++) adjacency[i] = new List<int>();
            foreach (var t in nfa.Transitions) adjacency[t.from].Add(t.to);

            var queue = new Queue<int>();
            depth[nfa.Start] = 0;
            queue.Enqueue(nfa.Start);
            while (queue.Count > 0)
            {
                int q = queue.Dequeue();
                foreach (int p in adjacency[q])
                    if (depth[p] < 0) { depth[p] = depth[q] + 1; queue.Enqueue(p); }
            }
            int maxDepth = depth.Max();
            for (int i = 0; i < depth.Length; i++)
                if (depth[i] < 0) depth[i] = ++maxDepth;

            const float dx = 1.9f, dy = 1.6f;
            var nodes = new StateNode[nfa.StateCount];
            foreach (var column in Enumerable.Range(0, nfa.StateCount).GroupBy(q => depth[q]))
            {
                var states = column.ToList();
                for (int k = 0; k < states.Count; k++)
                {
                    var pos = new Vector2(column.Key * dx, (k - (states.Count - 1) / 2f) * -dy);
                    nodes[states[k]] = _graph.AddNode(pos);
                }
            }
            for (int q = 0; q < nodes.Length; q++)
            {
                nodes[q].SetStart(q == nfa.Start);
                nodes[q].SetAccept(nfa.IsAccepting(q));
            }
            foreach (var t in nfa.Transitions)
                _graph.AddTransitionDirect(nodes[t.from], nodes[t.to], t.symbol ?? GraphBuilder.Epsilon);
            foreach (var e in _graph.Edges) e.Refresh();

            FitCamera();
        }

        private void FitCamera()
        {
            Rect b = _graph.Bounds();
            float aspect = _camera.aspect;
            float needH = (b.height + 3f) / 0.74f;
            float needW = (b.width + 3f) / 0.65f;
            _camera.orthographicSize = Mathf.Max(6f, Mathf.Max(needH, needW / aspect) / 2f);
            float size = _camera.orthographicSize;
            float offsetX = (0.24f - 0.11f) / 2f * (2f * size * aspect);
            float offsetY = (0.14f - 0.12f) / 2f * (2f * size);
            _camera.transform.position = new Vector3(b.center.x + offsetX, b.center.y + offsetY, -10f);
        }

        private IEnumerator Animate(string w, System.Action<int> onStep, System.Action<bool> onDone) =>
            Kind == AnswerKind.Dfa
                ? _runner.Run(_graph, w, onStep, onDone)
                : _runner.RunNfa(_graph, w, onStep, onDone);

        private void RunInput()
        {
            if (_runner.IsRunning || !ReadyToRun()) return;
            string w = Clean(_input.text);
            if (w == null) return;
            StartCoroutine(RunOne(w, showExpected: false));
        }

        private void RunTests()
        {
            if (_runner.IsRunning || !ReadyToRun()) return;
            StartCoroutine(RunAllTests());
        }

        private bool ReadyToRun()
        {
            if (_graph.StartNode != null) return true;
            _status.text = Kind == AnswerKind.Regex ? "Finish the expression first." : "Choose a start state first.";
            return false;
        }

        private void Check()
        {
            if (_runner.IsRunning || _validator == null) return;
            ValidationResult result;
            switch (Kind)
            {
                case AnswerKind.Dfa:
                    result = _validator.Validate(_graph.BuildDfa(out _));
                    break;
                case AnswerKind.Nfa:
                    result = _validator.Validate(_graph.BuildNfa(out _));
                    break;
                default:
                    if (_regex == null) { _status.text = "Finish the expression first."; return; }
                    result = _validator.Validate(_regex);
                    break;
            }

            string color = result.Verdict == Verdict.Correct ? "#59D973" : result.Verdict == Verdict.Incorrect ? "#F25959" : "#FFCC40";
            Log($"<b>Check:</b> <color={color}>{result.Message}</color>");
            _status.text = result.Message;

            if (result.Verdict == Verdict.Incorrect) _input.text = result.Counterexample;
        }

        private IEnumerator RunAllTests()
        {
            Log("<b>Run tests</b>");
            float normal = _runner.stepSeconds;
            _runner.stepSeconds = normal * 0.5f;
            int right = 0;
            foreach (string w in level.testStrings)
            {
                bool ok = false;
                yield return RunOne(w, showExpected: true, onResult: r => ok = r);
                if (ok) right++;
            }
            _runner.stepSeconds = normal;
            Log($"{right}/{level.testStrings.Length} test strings right. Press Check to test every string.");
        }

        private IEnumerator RunOne(string w, bool showExpected, System.Action<bool> onResult = null)
        {
            bool accepted = false;
            yield return Animate(w, i => ShowTape(w, i), a => accepted = a);

            string shown = w.Length == 0 ? "ε" : w;
            string verdict = accepted ? "accept" : "reject";
            if (showExpected && _validator != null)
            {
                bool expected = _validator.TargetAccepts(w);
                bool right = expected == accepted;
                Log(right
                    ? $"<color=#59D973>[ok]</color> {shown}: {verdict}"
                    : $"<color=#F25959>[x]</color> {shown}: {verdict} (should {(expected ? "accept" : "reject")})");
                onResult?.Invoke(right);
            }
            else
            {
                Log($"Run {shown}: <color={(accepted ? "#59D973" : "#F25959")}>{verdict}</color>");
                onResult?.Invoke(true);
            }
        }

        private string Clean(string text)
        {
            string w = new string((text ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray());
            if (w == "ε" || w == "@") w = "";
            char bad = w.FirstOrDefault(c => level.alphabet.IndexOf(c) < 0);
            if (bad != default(char))
            {
                _status.text = $"'{bad}' is not in this level's alphabet {AlphabetText()}.";
                return null;
            }
            return w;
        }

        private string AlphabetText() => "{" + string.Join(", ", level.alphabet.ToCharArray()) + "}";

        private void ShowTape(string w, int read)
        {
            if (w.Length == 0) { _tape.text = "Input: ε"; return; }
            string done = w.Substring(0, read), rest = w.Substring(read);
            _tape.text = $"Input: <color=#8C93A3>{done}</color><u><b>{rest}</b></u>";
        }

        private void Log(string line)
        {
            _logLines.Add(line);
            while (_logLines.Count > 18) _logLines.RemoveAt(0);
            _log.text = string.Join("\n", _logLines);
        }

        private string ToolHelp(EditorTool tool)
        {
            switch (tool)
            {
                case EditorTool.AddState: return "Add state: click empty board space. Drag a state to move it.";
                case EditorTool.Move: return "Move: drag states around.";
                case EditorTool.Connect:
                    return Kind == AnswerKind.Nfa
                        ? "Connect: pick a symbol (or ε), then drag from one state to another (or onto itself). Draw it again to remove it."
                        : "Connect: pick a symbol, then drag from one state to another (or onto itself). Draw it again to remove it.";
                case EditorTool.SetStart: return "Start: click the state the machine starts in.";
                case EditorTool.ToggleAccept: return "Accept: click a state to make it accepting (or not).";
                case EditorTool.Delete: return "Delete: click a state, or an arrow's label.";
                default: return "";
            }
        }

        internal static void LoadLevel(int number)
        {
            if (number < SceneManager.sceneCountInBuildSettings) SceneManager.LoadScene(number);
        }

        internal static Camera SetUpCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
            }
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.transform.position = new Vector3(0.8f, -0.4f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Background;
            if (cam.GetComponent<Physics2DRaycaster>() == null) cam.gameObject.AddComponent<Physics2DRaycaster>();
            return cam;
        }

        internal static void SetUpEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = canvasGo.transform;
            var panelColor = new Color(0.08f, 0.09f, 0.11f, 0.95f);

            var top = UiFactory.Panel(root, "Top", new Vector2(0, 0.86f), new Vector2(0.76f, 1), panelColor);
            UiFactory.Layout<VerticalLayoutGroup>(top, 4, 12);
            UiFactory.Text(top, $"<b>{level.title}</b>   <size=70%>alphabet {AlphabetText()}</size>", 34);
            UiFactory.Text(top, level.description, 24);
            _status = UiFactory.Text(top, "", 22);
            _status.color = Palette.Active;

            var levels = UiFactory.Panel(root, "Levels", new Vector2(0.76f, 0.86f), new Vector2(1, 1), panelColor);
            UiFactory.Layout<HorizontalLayoutGroup>(levels, 8, 14).childAlignment = TextAnchor.MiddleCenter;
            UiFactory.Button(levels, "Menu", () => LoadLevel(0), 110);
            for (int n = 1; n <= 3; n++)
            {
                int number = n;
                UiFactory.Button(levels, $"Level {n}", () => LoadLevel(number), 110);
            }

            var left = UiFactory.Panel(root, "Tools", new Vector2(0, 0.12f), new Vector2(0.11f, 0.86f), panelColor);
            UiFactory.Layout<VerticalLayoutGroup>(left, 8, 12).childAlignment = TextAnchor.UpperCenter;
            if (Kind == AnswerKind.Regex)
            {
                UiFactory.Text(left, "Tiles", 26, 170);
                foreach (char a in level.alphabet)
                {
                    string tile = a.ToString();
                    UiFactory.Button(left, tile, () => AddTile(tile), 170, 48);
                }
                UiFactory.Button(left, "+  (or)", () => AddTile("+"), 170, 48);
                UiFactory.Button(left, "*  (star)", () => AddTile("*"), 170, 48);
                UiFactory.Button(left, "(", () => AddTile("("), 170, 48);
                UiFactory.Button(left, ")", () => AddTile(")"), 170, 48);
                UiFactory.Button(left, "ε", () => AddTile("ε"), 170, 48);
                UiFactory.Button(left, "Undo", UndoTile, 170, 48);
                UiFactory.Button(left, "Clear", ClearTiles, 170, 48);
            }
            else
            {
                AddTool(left, "Add state", EditorTool.AddState);
                AddTool(left, "Move", EditorTool.Move);
                AddTool(left, "Connect", EditorTool.Connect);
                AddTool(left, "Start", EditorTool.SetStart);
                AddTool(left, "Accept", EditorTool.ToggleAccept);
                AddTool(left, "Delete", EditorTool.Delete);
                UiFactory.Button(left, "Clear", () => { if (!_runner.IsRunning) _graph.Clear(); });
            }

            var right = UiFactory.Panel(root, "Results", new Vector2(0.76f, 0.12f), new Vector2(1, 0.86f), panelColor);
            UiFactory.Layout<VerticalLayoutGroup>(right, 6, 14).childAlignment = TextAnchor.UpperLeft;
            _tape = UiFactory.Text(right, "Input:", 28, 420);
            _log = UiFactory.Text(right, "", 22, 420, 640);
            _log.alignment = TextAlignmentOptions.TopLeft;

            var bottom = UiFactory.Panel(root, "Controls", new Vector2(0, 0), new Vector2(1, 0.12f), panelColor);
            UiFactory.Layout<HorizontalLayoutGroup>(bottom, 10, 14);
            if (Kind == AnswerKind.Regex)
            {
                UiFactory.Text(bottom, "Expression:", 26, 150);
                _regexText = UiFactory.Text(bottom, "", 32, 520);
            }
            else
            {
                UiFactory.Text(bottom, "Symbol:", 26, 110);
                string symbols = Kind == AnswerKind.Nfa ? level.alphabet + GraphBuilder.Epsilon : level.alphabet;
                foreach (char a in symbols)
                {
                    char symbol = a;
                    _symbolButtons[a] = UiFactory.Button(bottom, a.ToString(), () => SelectSymbol(symbol), 64);
                }
                UiFactory.Text(bottom, "", 10, 30);
            }
            _input = UiFactory.Input(bottom, "string to run (blank = ε)", 320);
            _input.onSubmit.AddListener(_ => RunInput());
            UiFactory.Button(bottom, "Run", RunInput, 120);
            UiFactory.Button(bottom, "Run tests", RunTests, 170);
            UiFactory.Button(bottom, "Check", Check, 140);
        }

        private void AddTool(Transform parent, string label, EditorTool tool)
        {
            _toolButtons[tool] = UiFactory.Button(parent, label, () => SelectTool(tool), 170);
        }
    }
}
