using System;
using System.Collections.Generic;
using System.Linq;
using SmartphoneNovella.Data;
using SmartphoneNovella.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SmartphoneNovella
{
    public sealed partial class FantasyMessengerBootstrap : MonoBehaviour
    {
        private enum View { Onboarding, Discover, Messages, Profile, Skills, Settings, Chat }

        private const string SaveKey = "FantasyMessenger.Stories.1";
        private static readonly Color Ink = Hex("#0A101D");
        private static readonly Color Panel = Hex("#141D31");
        private static readonly Color Raised = Hex("#1D2940");
        private static readonly Color Line = Hex("#303B51");
        private static readonly Color TextColor = Hex("#F7EBDD");
        private static readonly Color Muted = Hex("#ABB5C8");
        private static readonly Color Gold = Hex("#F2BE76");
        private static readonly Color GoldDark = Hex("#35271F");
        private static readonly Color Rose = Hex("#EAA6B8");
        private static readonly Color PaleRed = Hex("#F1B7B1");

        [SerializeField] private MessengerContentLibrary content;
        [SerializeField] private Sprite veylanNightBackdrop;
        [SerializeField] private Sprite emberOrbMark;

        private RectTransform canvasRoot;
        private RectTransform safeRoot;
        private RectTransform phone;
        private RectTransform page;
        private RectTransform header;
        private RectTransform nav;
        private RectTransform overlay;
        private RectTransform desktopCopy;
        private CanvasScaler scaler;
        private Font bodyFont;
        private Font titleFont;
        private Sprite rounded;
        private Sprite circle;
        private Sprite fade;
        private Sprite city;
        private AudioSource sound;
        private AudioClip chime;
        private MessengerSession session;
        private View view;
        private ChatState activeChat;
        private string request;
        private string matched;
        private bool resetPrompt;
        private string notice;
        private RectTransform toastRoot;
        private float toastUntil;
        private Vector2Int resolution;
        private Rect screenSafe;
        private bool editing;
        private int profileStep;
        private string draftName = "";
        private string draftAbout = "";
        private string draftIntention = "";
        private string draftEmblem = "✦";
        private List<string> draftInterests = new List<string>();
        private readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, AudioClip> voices = new Dictionary<string, AudioClip>();
        private Button profileNext;
        private ChatMessage mediaMessage;

        private void Awake()
        {
            if (content == null)
            {
                Debug.LogError("Fantasy Messenger requires its Content Library.", this);
                enabled = false;
                return;
            }

            bodyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleFont = Font.GetOSInstalledFontNames().Contains("Georgia")
                ? Font.CreateDynamicFontFromOSFont("Georgia", 36) : bodyFont;
            rounded = Shape("Rounded panel", 64, 15, true);
            circle = Shape("Circle mask", 128, 64, false);
            fade = Gradient();
            city = Art("City") ?? veylanNightBackdrop;
            emberOrbMark = Art("Ember") ?? emberOrbMark;
            if (Camera.main == null)
            {
                var display = new GameObject("Messenger Display", typeof(Camera));
                display.transform.SetParent(transform, false);
                var camera = display.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Ink;
                camera.cullingMask = 0;
            }
            if (FindFirstObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            chime = MakeChime();
            session = new MessengerSession(content, PlayerPrefs.GetString(SaveKey), Time.unscaledTime);
            view = session.HasProfile ? View.Discover : View.Onboarding;

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var system = new GameObject("Messenger Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                system.transform.SetParent(transform, false);
            }

            var root = new GameObject("Fantasy Messenger", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasRoot = (RectTransform)root.transform;
            scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(510, 940);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var world = Box(canvasRoot, "Вейлан", Ink);
            Fill(world.rectTransform);
            if (city != null) AddCover(world.rectTransform, "Панорама города", city);
            Fill(Box(canvasRoot, "Свет экрана", new Color(.02f, .03f, .07f, .20f)).rectTransform);
            desktopCopy = RectNode(canvasRoot, "Название на фоне");
            Place(desktopCopy, .21f, .52f, 290, 230);
            var brand = Label(desktopCopy, "Fantasy\nMessenger", 39, TextColor, TextAnchor.MiddleLeft, true);
            Top(brand.rectTransform, 0, 130);
            Top(Label(desktopCopy, "Знакомства между мирами", 19, Gold).rectTransform, 125, 38);

            safeRoot = RectNode(canvasRoot, "Безопасная область");
            phone = Box(safeRoot, "Экран телефона", Ink).rectTransform;
            phone.gameObject.AddComponent<RectMask2D>();
            header = RectNode(phone, "Шапка");
            page = RectNode(phone, "Страница");
            nav = RectNode(phone, "Вкладки");
            overlay = RectNode(phone, "Диалоги");
            Fill(overlay);
            toastRoot = RectNode(phone, "Уведомление");
            Bottom(toastRoot, 90, 43, 20);
            Resize();
            Render();
        }

        private void LateUpdate()
        {
            if (resolution.x != Screen.width || resolution.y != Screen.height || screenSafe != Screen.safeArea)
                Resize();

            if (session.Tick(Time.unscaledTime, view == View.Chat ? activeChat?.girlId : null, out string latest))
            {
                Save();
                if (latest != null && session.Alerts)
                {
                    string name = content.FindCharacter(latest).displayName;
                    Toast(session.Incoming.Contains(latest) ? $"{name} поставила вам лайк" : $"Новое сообщение · {name}");
                }
                if (view != View.Onboarding)
                {
                    if (mediaMessage != null || view == View.Profile || view == View.Skills || view == View.Settings)
                    {
                        Clear(header);
                        Clear(nav);
                        RenderHeader();
                        RenderNav();
                    }
                    else Render();
                }
            }
            if (toastRoot.childCount > 0 && Time.unscaledTime > toastUntil)
                Clear(toastRoot);
        }

        private void Resize()
        {
            resolution = new Vector2Int(Screen.width, Screen.height);
            screenSafe = Screen.safeArea;
            Rect area = screenSafe;
            safeRoot.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safeRoot.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
            bool wide = Screen.width > Screen.height;
            desktopCopy.gameObject.SetActive(Screen.width > Screen.height * 1.48f);
            // Keep the readable handset dimensions at desktop aspect ratios and fill the mobile safe area.
            if (wide)
            {
                float actualScale = Mathf.Min(Screen.width / 510f, Screen.height / 940f);
                Place(phone, .55f, .5f, 478, Mathf.Min(912, area.height / actualScale - 14));
            }
            else Fill(phone);
        }

        private void Render()
        {
            Clear(page);
            Clear(header);
            Clear(nav);
            Clear(overlay);
            Fill(page, 19, view == View.Onboarding ? 18 : 83, 19, 84);
            RenderHeader();
            if (view != View.Onboarding) RenderNav();
            switch (view)
            {
                case View.Onboarding: RenderOnboarding(); break;
                case View.Discover: RenderDiscover(); break;
                case View.Messages: RenderMessages(); break;
                case View.Chat: RenderChat(); break;
                case View.Profile: RenderProfile(); break;
                case View.Skills: RenderSkills(); break;
                case View.Settings: RenderSettings(); break;
            }
            if (mediaMessage != null) RenderMedia();
            else if (matched != null) RenderMatch();
            else if (request != null) RenderRequest();
            else if (resetPrompt) RenderReset();
        }

        private void RenderHeader()
        {
            var bar = Box(header, "Верхняя панель", Panel);
            Fill(header);
            Top(bar.rectTransform, 0, 72);
            Bottom(Box(bar.rectTransform, "Разделитель", Line).rectTransform, 0, 1);

            bool back = view == View.Chat || view == View.Skills || view == View.Settings || (view == View.Onboarding && (profileStep > 0 || editing));
            if (back)
            {
                var button = ActionButton(bar.rectTransform, "‹", () =>
                {
                    if (view == View.Onboarding && profileStep > 0) { profileStep--; Render(); }
                    else if (view == View.Onboarding) { editing = false; Go(View.Profile); }
                    else Go(view == View.Chat ? View.Messages : View.Profile);
                }, Raised, TextColor, 29);
                Edge(button, false, 14, 43, 43);
            }
            else if (emberOrbMark != null)
            {
                var mark = Box(bar.rectTransform, "Эмблема", Color.white, emberOrbMark);
                Edge(mark.rectTransform, false, 12, 49, 49);
                mark.preserveAspect = true;
            }

            string title = view == View.Chat ? content.FindCharacter(activeChat.girlId).displayName : "Fantasy Messenger";
            string subtitle = view == View.Chat ? content.FindCharacter(activeChat.girlId).world : "ЗНАКОМСТВА МЕЖДУ МИРАМИ";
            var titleLabel = Label(bar.rectTransform, title, 23, TextColor, TextAnchor.MiddleLeft, true);
            Top(titleLabel.rectTransform, 10, 28, 68, 80);
            Top(Label(bar.rectTransform, subtitle, 11, Gold).rectTransform, 40, 18, 68, 80);

            if (view == View.Onboarding)
                Edge(Label(bar.rectTransform, $"{profileStep + 1} / 2", 15, Muted, TextAnchor.MiddleCenter).rectTransform, true, 12, 57, 42);
            else
            {
                int count = session.Incoming.Count;
                var incoming = ActionButton(bar.rectTransform, count > 0 ? $"♥ {count}" : "♡",
                    () => Go(View.Messages), count > 0 ? GoldDark : Raised, count > 0 ? Gold : Muted, count > 0 ? 16 : 23);
                Edge(incoming, true, 14, 57, 42);
            }
        }

        private void RenderNav()
        {
            Fill(nav);
            var baseBar = Box(nav, "Вкладки", Panel);
            Bottom(baseBar.rectTransform, 0, 71);
            Top(Box(baseBar.rectTransform, "Разделитель", Line).rectTransform, 0, 1);
            int unread = session.Chats.Count(chat => chat.unread) + session.Incoming.Count;
            Tab(0, view == View.Messages || view == View.Chat, unread == 0 ? "◌\nПисьма" : $"◌ {unread}\nПисьма", View.Messages);
            Tab(1, view == View.Discover, "✦\nОтклики", View.Discover);
            Tab(2, view == View.Profile || view == View.Skills || view == View.Settings, "◇\nДосье", View.Profile);

            void Tab(int index, bool selected, string title, View destination)
            {
                var button = ActionButton(baseBar.rectTransform, title, () => Go(destination),
                    selected ? GoldDark : Panel, selected ? Gold : Muted, 15);
                button.anchorMin = new Vector2(index / 3f, 0);
                button.anchorMax = new Vector2((index + 1) / 3f, 1);
                button.offsetMin = new Vector2(7, 7);
                button.offsetMax = new Vector2(-7, -7);
            }
        }

        private void Go(View destination)
        {
            if (view == View.Chat && destination != View.Chat) StopPlayback();
            view = destination;
            request = matched = null;
            mediaMessage = null;
            if (destination == View.Messages || destination == View.Discover)
                activeChat = null;
            Render();
        }

        private void OpenChat(ChatState chat)
        {
            if (chat == null) return;
            activeChat = chat;
            activeChat.unread = false;
            Save();
            Go(View.Chat);
        }

        private void Save()
        {
            PlayerPrefs.SetString(SaveKey, session.Save());
            PlayerPrefs.Save();
        }

        private void Toast(string detail)
        {
            notice = detail;
            toastUntil = Time.unscaledTime + 2.8f;
            Clear(toastRoot);
            var shell = Box(toastRoot, "Уведомление", GoldDark, rounded);
            Fill(shell.rectTransform);
            Fill(Label(shell.rectTransform, notice, 14, Gold, TextAnchor.MiddleCenter, bold: true).rectTransform, 8, 2, 8, 2);
            if (session.Sound && !sound.isPlaying) sound.PlayOneShot(chime, .35f);
        }

        private Sprite Art(string key)
        {
            if (!art.TryGetValue(key, out Sprite sprite))
            {
                Texture2D texture = Resources.Load<Texture2D>("WorldArt/" + key);
                if (texture != null)
                {
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f);
                    sprite.name = key;
                }
                art.Add(key, sprite);
            }
            return sprite;
        }

        private Sprite Portrait(CharacterDefinition girl) => Art("Portrait-" + girl.id) ?? girl.portrait;

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }

        private static AudioClip MakeChime()
        {
            const int sampleRate = 22050;
            var samples = new float[(int)(sampleRate * .32f)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)sampleRate;
                samples[i] = (Mathf.Sin(time * 440 * Mathf.PI * 2) + .5f * Mathf.Sin(time * 659 * Mathf.PI * 2)) *
                    Mathf.Min(1, time * 220) * Mathf.Exp(-time * 13) * .22f;
            }
            AudioClip clip = AudioClip.Create("Messenger chime", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
