using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AcceptState.Game
{
    public class TitleScreen : MonoBehaviour
    {
        private void Start()
        {
            LevelController.SetUpCamera();
            LevelController.SetUpEventSystem();

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var column = UiFactory.Panel(canvasGo.transform, "Menu", new Vector2(0.3f, 0.12f), new Vector2(0.7f, 0.88f),
                new Color(0.08f, 0.09f, 0.11f, 0.95f));
            UiFactory.Layout<VerticalLayoutGroup>(column, 18, 40).childAlignment = TextAnchor.UpperCenter;

            Centered(UiFactory.Text(column, "<b>Accept State</b>", 96, 680, 130));
            var tagline = UiFactory.Text(column, "A puzzle game where the levels are regular languages", 30, 680, 50);
            tagline.color = Palette.Active;
            Centered(tagline);
            UiFactory.Text(column, "", 10, 680, 20);

            AddLevel(column, 1, "Level 1: Build a DFA");
            AddLevel(column, 2, "Level 2: Build an NFA");
            AddLevel(column, 3, "Level 3: Write a regular expression");

            UiFactory.Text(column, "", 10, 680, 20);
            Centered(UiFactory.Text(column,
                "Each level names a language. Build an answer, press Run to watch strings move through it, " +
                "and press Check to test it on every possible string.", 24, 640, 110));
        }

        private static void AddLevel(Transform parent, int number, string label)
        {
            Button b = UiFactory.Button(parent, label, () => LevelController.LoadLevel(number), 560, 80);
            b.GetComponentInChildren<TMP_Text>().fontSize = 32;
        }

        private static void Centered(TMP_Text text) => text.alignment = TextAlignmentOptions.Center;
    }
}
