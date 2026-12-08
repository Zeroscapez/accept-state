using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AcceptState.Game
{
    public static class UiFactory
    {
        public static RectTransform Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = color;
            return rt;
        }

        public static T Layout<T>(RectTransform panel, int spacing, int padding) where T : HorizontalOrVerticalLayoutGroup
        {
            var layout = panel.gameObject.AddComponent<T>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            return layout;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, float preferredWidth = -1, float preferredHeight = -1)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = Palette.Ink;
            Size(go, preferredWidth, preferredHeight);
            return tmp;
        }

        public static Button Button(Transform parent, string label, Action onClick, float width = 160, float height = 56)
        {
            GameObject go = TMP_DefaultControls.CreateButton(new TMP_DefaultControls.Resources());
            go.name = "Button " + label;
            go.transform.SetParent(parent, false);
            var text = go.GetComponentInChildren<TMP_Text>();
            text.text = label;
            text.fontSize = 24;
            var button = go.GetComponent<Button>();
            button.onClick.AddListener(() => onClick());
            Size(go, width, height);
            return button;
        }

        public static TMP_InputField Input(Transform parent, string placeholder, float width = 260, float height = 56)
        {
            GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            go.name = "Input";
            go.transform.SetParent(parent, false);
            var field = go.GetComponent<TMP_InputField>();
            ((TMP_Text)field.placeholder).text = placeholder;
            field.textComponent.fontSize = 24;
            ((TMP_Text)field.placeholder).fontSize = 24;
            Size(go, width, height);
            return field;
        }

        public static void SetSelected(Button button, bool selected)
        {
            button.GetComponent<Image>().color = selected ? Palette.Active : Color.white;
        }

        private static void Size(GameObject go, float width, float height)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            if (width > 0) le.preferredWidth = width;
            if (height > 0) le.preferredHeight = height;
        }
    }
}
