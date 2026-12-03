using UnityEngine;
using UnityEngine.UI;

namespace VIP.MusicTech.AreaPopups
{
    public static class AreaPopupUIFactory
    {
        public static readonly Color PanelColor = new Color(0.09f, 0.11f, 0.15f, 0.94f);
        public static readonly Color HeaderColor = new Color(0.13f, 0.16f, 0.22f, 0.96f);
        public static readonly Color ButtonNormal = new Color(0.18f, 0.22f, 0.29f, 1f);
        public static readonly Color Accent = new Color(0.28f, 0.58f, 0.78f, 1f);
        public static readonly Color TextColor = new Color(0.95f, 0.96f, 0.98f, 1f);
        public static readonly Color MutedText = new Color(0.76f, 0.80f, 0.86f, 1f);

        public static Font DefaultFont()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return font;
        }

        public static AreaPopupPanel CreateWorldPopup(Transform parent, StudioAreaId areaId, Vector3 localPosition)
        {
            var root = new GameObject(
                areaId + " Popup",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(CanvasGroup));
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPosition;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one * 0.0014f;

            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 50;

            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(860f, 440f);

            var scaler = root.GetComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 2f;

            var group = root.GetComponent<CanvasGroup>();

            var background = CreateImage("Background", root.transform, PanelColor);
            Stretch(background.rectTransform);

            var accent = CreateImage("Accent", root.transform, Accent);
            var accentRt = accent.rectTransform;
            accentRt.anchorMin = new Vector2(0f, 0f);
            accentRt.anchorMax = new Vector2(0f, 1f);
            accentRt.pivot = new Vector2(0f, 0.5f);
            accentRt.sizeDelta = new Vector2(12f, 0f);
            accentRt.anchoredPosition = Vector2.zero;

            // Header bar with station title + step counter
            var header = CreateImage("Header", root.transform, HeaderColor);
            var headerRt = header.rectTransform;
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.offsetMin = new Vector2(12f, -68f);
            headerRt.offsetMax = new Vector2(0f, 0f);

            var title = CreateText("Title", header.transform, areaId.ToString(), 32, TextAnchor.MiddleLeft, FontStyle.Bold);
            var titleRt = title.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0f);
            titleRt.anchorMax = new Vector2(0.78f, 1f);
            titleRt.offsetMin = new Vector2(24f, 0f);
            titleRt.offsetMax = new Vector2(-8f, 0f);

            var stepCounter = CreateText("StepCounter", header.transform, "1 / 1", 20, TextAnchor.MiddleRight, FontStyle.Normal);
            stepCounter.color = MutedText;
            var stepRt = stepCounter.rectTransform;
            stepRt.anchorMin = new Vector2(0.78f, 0f);
            stepRt.anchorMax = new Vector2(1f, 1f);
            stepRt.offsetMin = new Vector2(8f, 0f);
            stepRt.offsetMax = new Vector2(-24f, 0f);

            // Interactive topic button strip
            var tabsGo = new GameObject("TopicTabs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabsGo.transform.SetParent(root.transform, false);
            var tabsRt = tabsGo.GetComponent<RectTransform>();
            tabsRt.anchorMin = new Vector2(0f, 1f);
            tabsRt.anchorMax = new Vector2(1f, 1f);
            tabsRt.pivot = new Vector2(0.5f, 1f);
            tabsRt.offsetMin = new Vector2(28f, -126f);
            tabsRt.offsetMax = new Vector2(-24f, -78f);

            var tabsLayout = tabsGo.GetComponent<HorizontalLayoutGroup>();
            tabsLayout.spacing = 8f;
            tabsLayout.childAlignment = TextAnchor.MiddleLeft;
            tabsLayout.childControlWidth = true;
            tabsLayout.childControlHeight = true;
            tabsLayout.childForceExpandWidth = true;
            tabsLayout.childForceExpandHeight = true;

            // Selected topic heading
            var topicHeading = CreateText("TopicHeading", root.transform, "Overview", 26, TextAnchor.UpperLeft, FontStyle.Bold);
            topicHeading.color = Accent;
            var headingRt = topicHeading.rectTransform;
            headingRt.anchorMin = new Vector2(0f, 1f);
            headingRt.anchorMax = new Vector2(1f, 1f);
            headingRt.pivot = new Vector2(0.5f, 1f);
            headingRt.offsetMin = new Vector2(28f, -172f);
            headingRt.offsetMax = new Vector2(-24f, -136f);

            // Body text
            var body = CreateText("Body", root.transform, "Enter this area to learn more.", 22, TextAnchor.UpperLeft, FontStyle.Normal);
            body.color = MutedText;
            var bodyRt = body.rectTransform;
            bodyRt.anchorMin = new Vector2(0f, 0f);
            bodyRt.anchorMax = new Vector2(1f, 1f);
            bodyRt.offsetMin = new Vector2(28f, 76f);
            bodyRt.offsetMax = new Vector2(-24f, -178f);

            // Footer with Prev / Next buttons
            var footerGo = new GameObject("Footer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            footerGo.transform.SetParent(root.transform, false);
            var footerRt = footerGo.GetComponent<RectTransform>();
            footerRt.anchorMin = new Vector2(0f, 0f);
            footerRt.anchorMax = new Vector2(1f, 0f);
            footerRt.pivot = new Vector2(0.5f, 0f);
            footerRt.offsetMin = new Vector2(28f, 18f);
            footerRt.offsetMax = new Vector2(-24f, 64f);

            var footerLayout = footerGo.GetComponent<HorizontalLayoutGroup>();
            footerLayout.spacing = 16f;
            footerLayout.childAlignment = TextAnchor.MiddleRight;
            footerLayout.childControlWidth = true;
            footerLayout.childControlHeight = true;
            footerLayout.childForceExpandWidth = false;
            footerLayout.childForceExpandHeight = true;

            var prevBtn = CreateButton("PrevButton", footerGo.transform, "< Prev", 20);
            prevBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 140f;

            var nextBtn = CreateButton("NextButton", footerGo.transform, "Next >", 20);
            nextBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 140f;

            var panel = root.AddComponent<AreaPopupPanel>();
            panel.Configure(areaId, title, body, group, accent, topicHeading, stepCounter, tabsGo.transform, prevBtn, nextBtn);
            return panel;
        }

        public static Button CreateButton(string name, Transform parent, string label, int fontSize)
        {
            var image = CreateImage(name, parent, ButtonNormal);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            button.colors = colors;

            var text = CreateText("Label", image.transform, label, fontSize, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(text.rectTransform);
            text.raycastTarget = false;
            return button;
        }

        public static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text CreateText(string name, Transform parent, string content, int size, TextAnchor anchor, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = DefaultFont();
            text.text = content;
            text.fontSize = size;
            text.color = TextColor;
            text.alignment = anchor;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
