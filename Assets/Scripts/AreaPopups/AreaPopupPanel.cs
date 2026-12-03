using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VIP.MusicTech.AreaPopups
{
    [Serializable]
    public sealed class AreaTutorialTopic
    {
        public string Label;
        public string Heading;
        [TextArea(2, 5)] public string Body;

        public AreaTutorialTopic() { }

        public AreaTutorialTopic(string label, string heading, string body)
        {
            Label = label;
            Heading = heading;
            Body = body;
        }
    }

    /// <summary>World or screen UI panel shown when the player enters a studio area, with interactive topic tabs.</summary>
    public sealed class AreaPopupPanel : MonoBehaviour
    {
        [SerializeField] private StudioAreaId areaId;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Text titleLabel;
        [SerializeField] private Text topicHeadingLabel;
        [SerializeField] private Text bodyLabel;
        [SerializeField] private Text stepCounterLabel;
        [SerializeField] private Transform topicButtonContainer;
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Graphic accentBar;
        [SerializeField] private float fadeSpeed = 8f;
        [SerializeField] private bool billboardToCamera = true;

        private readonly List<AreaTutorialTopic> topics = new List<AreaTutorialTopic>();
        private readonly List<Button> topicButtons = new List<Button>();
        private int currentTopicIndex;
        private float targetAlpha;
        private Camera viewCamera;
        private Canvas worldCanvas;

        public StudioAreaId AreaId => areaId;
        public int CurrentTopicIndex => currentTopicIndex;

        public void Configure(
            StudioAreaId id,
            Text title,
            Text body,
            CanvasGroup group,
            Graphic accent = null,
            Text topicHeading = null,
            Text stepCounter = null,
            Transform buttonContainer = null,
            Button prev = null,
            Button next = null)
        {
            areaId = id;
            titleLabel = title;
            bodyLabel = body;
            canvasGroup = group;
            accentBar = accent;
            topicHeadingLabel = topicHeading;
            stepCounterLabel = stepCounter;
            topicButtonContainer = buttonContainer;
            prevButton = prev;
            nextButton = next;

            if (prevButton != null)
            {
                prevButton.onClick.RemoveAllListeners();
                prevButton.onClick.AddListener(PreviousTopic);
            }
            if (nextButton != null)
            {
                nextButton.onClick.RemoveAllListeners();
                nextButton.onClick.AddListener(NextTopic);
            }

            HideImmediate();
        }

        public void ApplyContent(string title, string body)
        {
            if (titleLabel != null) titleLabel.text = title;
            if (topics.Count == 0 && bodyLabel != null) bodyLabel.text = body;
        }

        public void SetTopics(string stationTitle, IList<AreaTutorialTopic> tutorialTopics)
        {
            if (titleLabel != null) titleLabel.text = stationTitle;
            topics.Clear();
            if (tutorialTopics != null)
            {
                for (int i = 0; i < tutorialTopics.Count; i++)
                {
                    if (tutorialTopics[i] != null) topics.Add(tutorialTopics[i]);
                }
            }

            RebuildTopicButtons();
            SelectTopic(0);
        }

        public void SelectTopic(int index)
        {
            if (topics.Count == 0) return;
            currentTopicIndex = Mathf.Clamp(index, 0, topics.Count - 1);
            var topic = topics[currentTopicIndex];

            if (topicHeadingLabel != null) topicHeadingLabel.text = topic.Heading;
            if (bodyLabel != null) bodyLabel.text = topic.Body;
            if (stepCounterLabel != null) stepCounterLabel.text = $"{currentTopicIndex + 1} / {topics.Count}";

            for (int i = 0; i < topicButtons.Count; i++)
            {
                var btn = topicButtons[i];
                if (btn == null || btn.targetGraphic == null) continue;
                btn.targetGraphic.color = i == currentTopicIndex
                    ? AreaPopupUIFactory.Accent
                    : AreaPopupUIFactory.ButtonNormal;
            }
        }

        public void NextTopic()
        {
            if (topics.Count == 0) return;
            SelectTopic((currentTopicIndex + 1) % topics.Count);
        }

        public void PreviousTopic()
        {
            if (topics.Count == 0) return;
            SelectTopic((currentTopicIndex - 1 + topics.Count) % topics.Count);
        }

        public void Show()
        {
            gameObject.SetActive(true);
            targetAlpha = 1f;
            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }
        }

        public void Hide()
        {
            targetAlpha = 0f;
            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
        }

        public void HideImmediate()
        {
            targetAlpha = 0f;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
        }

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            worldCanvas = GetComponent<Canvas>();
            viewCamera = Camera.main;
            if (worldCanvas != null && worldCanvas.worldCamera == null)
                worldCanvas.worldCamera = viewCamera;
            HideImmediate();
        }

        private void LateUpdate()
        {
            if (canvasGroup != null)
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, fadeSpeed * Time.unscaledDeltaTime);

            if (!billboardToCamera || targetAlpha <= 0f) return;
            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera == null) return;

            Vector3 forward = transform.position - viewCamera.transform.position;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
        }

        private void RebuildTopicButtons()
        {
            topicButtons.Clear();
            if (topicButtonContainer == null) return;

            for (int i = topicButtonContainer.childCount - 1; i >= 0; i--)
            {
                var child = topicButtonContainer.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }

            for (int i = 0; i < topics.Count; i++)
            {
                int capturedIndex = i;
                var btn = AreaPopupUIFactory.CreateButton(
                    "Topic_" + i,
                    topicButtonContainer,
                    topics[i].Label,
                    18);
                btn.onClick.AddListener(() => SelectTopic(capturedIndex));
                topicButtons.Add(btn);
            }
        }
    }
}
