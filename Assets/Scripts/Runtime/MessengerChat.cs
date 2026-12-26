using System;
using SmartphoneNovella.Data;
using SmartphoneNovella.Runtime;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace SmartphoneNovella
{
    public sealed partial class FantasyMessengerBootstrap
    {
        private VideoPlayer video;
        private RenderTexture videoFrame;
        private RawImage videoImage;

        private void RenderChat()
        {
            ChatState chat = activeChat;
            CharacterDefinition girl = content.FindCharacter(chat.girlId);
            var connection = Box(page, "Близость", Panel, rounded).rectTransform;
            Top(connection, 0, 49);
            Top(Label(connection, $"♥  {chat.affinity} / 100", 16, Rose, bold: true).rectTransform, 0, 47, 13, 0);
            Top(Label(connection, $"История   {chat.chapter} / {MessengerSession.ChapterCount}", 15, Muted, TextAnchor.MiddleRight).rectTransform, 0, 47, 0, 13);
            bool ready = chat.status == ChatStatus.Idle;
            bool finished = chat.chapter >= MessengerSession.ChapterCount;
            float composeHeight = !ready || finished ? 65 : 207;
            var log = Scrollable(page, out ScrollRect scroll, composeHeight + 8, 58);

            foreach (ChatMessage message in chat.messages) MessageRow(log, girl, message);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(log);
            scroll.verticalNormalizedPosition = 0;

            if (!ready || finished)
            {
                string status = finished ? "✦   Глава завершена" : chat.status == ChatStatus.Typing ?
                    $"{girl.displayName} печатает…" : "Сообщение доставлено · ждём ответ";
                RectTransform box = Box(page, "Состояние разговора", Panel, rounded).rectTransform;
                Bottom(box, 0, 60);
                Fill(Label(box, status, 16, finished ? Gold : Muted, TextAnchor.MiddleCenter).rectTransform);
                return;
            }

            StoryChapter chapter = StoryRoutes.Get(chat.girlId).chapters[chat.chapter];
            var composer = Box(page, "Выбор ответа", Panel, rounded).rectTransform;
            Bottom(composer, 0, composeHeight);
            Top(Label(composer, chapter.prompt, 17, Gold, bold: true).rectTransform, 7, 28, 12, 12);
            for (int i = 0; i < chapter.choices.Length; i++)
            {
                int index = i;
                StoryChoice choice = chapter.choices[i];
                string reason = session.LockedReason(chat, choice);
                string title = choice.media == MessageKind.Text ? choice.line : $"{MediaLabel(choice.media)} · {choice.line}";
                if (reason.Length > 0) title += $"\nТребуется {reason}";
                var button = ActionButton(composer, title, reason.Length == 0 ? () =>
                {
                    if (session.Send(chat, index, Time.unscaledTime)) { Save(); Render(); }
                } : null, i == 0 ? Raised : GoldDark, reason.Length == 0 ? TextColor : Muted, 15);
                Top(button, 40 + i * 75, 67, 8, 8);
            }
        }

        private void MessageRow(RectTransform parent, CharacterDefinition girl, ChatMessage message)
        {
            var row = RectNode(parent, message.outgoing ? "Ваше сообщение" : girl.displayName);
            float extra = message.kind == MessageKind.Text ? 0 : 46;
            var bubble = Box(row, "Реплика", message.outgoing ? GoldDark : Panel, rounded).rectTransform;
            Fill(bubble, message.outgoing ? 48 : 0, 0, message.outgoing ? 0 : 48);
            if (message.outgoing)
            {
                var seal = Box(row, "Знак игрока", GoldDark, circle).rectTransform;
                Edge(seal, false, 6, 33, 33);
                Fill(Label(seal, session.Player.portraitId, 17, Gold, TextAnchor.MiddleCenter).rectTransform);
            }
            var text = Label(bubble, message.body, 16, TextColor);
            float width = Mathf.Max(180, phone.rect.width - 119);
            TextGenerationSettings settings = text.GetGenerationSettings(new Vector2(width, 0));
            float preferred = text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text, settings) / text.pixelsPerUnit;
            Row(row, Mathf.Clamp(preferred + 24, 49, 166) + extra);
            Fill(text.rectTransform, 13, 8, 13, 8 + extra);
            if (extra == 0) return;
            var media = ActionButton(bubble, MediaLabel(message.kind), () =>
            {
                mediaMessage = message;
                Clear(overlay);
                RenderMedia();
            }, Raised, Gold, 15);
            Top(media, 6, 40, 7, 7);
        }

        private static string MediaLabel(MessageKind kind) => kind switch
        {
            MessageKind.Voice => "▶ Голосовое",
            MessageKind.Photo => "◇ Фотография",
            MessageKind.Video => "◉ Видеокружок",
            _ => "Сообщение"
        };

        private RectTransform Dialog(string title, float height, Action close)
        {
            var veil = Box(overlay, "Затемнение", new Color(.02f, .03f, .06f, .84f));
            veil.raycastTarget = true;
            Fill(veil.rectTransform);
            var card = Box(veil.rectTransform, "Окно", Panel, rounded).rectTransform;
            Fill(card, 15, 0, 15, 0);
            card.anchorMin = new Vector2(0, .5f);
            card.anchorMax = new Vector2(1, .5f);
            card.offsetMin = new Vector2(15, -height / 2);
            card.offsetMax = new Vector2(-15, height / 2);
            Top(Label(card, title, 26, TextColor, TextAnchor.MiddleCenter, true).rectTransform, 12, 48, 42, 42);
            Top(ActionButton(card, "×", close, Raised, Muted, 24), 11, 42, 3, 5);
            RectTransform closeButton = (RectTransform)card.GetChild(card.childCount - 1);
            closeButton.anchorMin = closeButton.anchorMax = Vector2.one;
            closeButton.offsetMin = new Vector2(-49, -53);
            closeButton.offsetMax = new Vector2(-8, -11);
            return card;
        }

        private void RenderRequest()
        {
            string id = request;
            CharacterDefinition girl = content.FindCharacter(id);
            var card = Dialog("Входящий лайк", 395, () => { request = null; Render(); });
            Avatar(card, girl, .5f, .64f, 122);
            Top(Label(card, $"{girl.displayName} поставила вам лайк", 24, TextColor, TextAnchor.MiddleCenter, true).rectTransform, 219, 52, 13, 13);
            Top(Label(card, girl.world, 15, Muted, TextAnchor.MiddleCenter).rectTransform, 270, 32, 13, 13);
            var yes = ActionButton(card, session.LikedByPlayer(id) ? "♥  Открыть связь" : "♥  Ответить лайком", () =>
            {
                ChatState chat = session.Accept(id);
                request = null;
                if (chat != null) matched = id;
                Save();
                Render();
            }, Gold, Ink, 15);
            Column(yes, .04f, .59f, 18, 54);
            var no = ActionButton(card, "Отклонить", () =>
            {
                session.Decline(id);
                request = null;
                Save();
                Render();
            }, Raised, Muted, 14);
            Column(no, .61f, .96f, 18, 54);
        }

        private void RenderMatch()
        {
            string id = matched;
            CharacterDefinition girl = content.FindCharacter(id);
            var card = Dialog("Взаимная симпатия", 381, () => { matched = null; Render(); });
            Avatar(card, girl, .5f, .63f, 130);
            Top(Label(card, $"{girl.displayName} уже написала вам", 24, TextColor, TextAnchor.MiddleCenter, true).rectTransform, 225, 59, 12, 12);
            Bottom(ActionButton(card, "Открыть первое письмо  ›",
                () => OpenChat(System.Linq.Enumerable.FirstOrDefault(session.Chats, item => item.girlId == id)), Gold, Ink), 18, 56, 18);
        }

        private void RenderReset()
        {
            var card = Dialog("Начать заново?", 248, () => { resetPrompt = false; Render(); });
            Top(Label(card, "Анкета, переписки и навыки будут удалены.", 17, Muted, TextAnchor.MiddleCenter).rectTransform, 74, 73, 21, 21);
            Bottom(ActionButton(card, "Удалить прогресс", () =>
            {
                session = new MessengerSession(content, null, Time.unscaledTime);
                PlayerPrefs.DeleteKey(SaveKey);
                PlayerPrefs.Save();
                resetPrompt = editing = false;
                draftName = draftAbout = draftIntention = "";
                draftEmblem = "✦";
                draftInterests.Clear();
                profileStep = 0;
                activeChat = null;
                Clear(toastRoot);
                Go(View.Onboarding);
            }, Raised, PaleRed), 17, 52, 16);
        }

        private void RenderMedia()
        {
            ChatMessage message = mediaMessage;
            string id = activeChat.girlId;
            var card = Dialog(MediaLabel(message.kind), 544, () =>
            {
                StopPlayback();
                mediaMessage = null;
                Clear(overlay);
            });
            var frame = Box(card, "Вложение", Raised, message.kind == MessageKind.Video ? circle : rounded).rectTransform;
            Place(frame, .5f, .58f, 310, 310);
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (message.kind == MessageKind.Voice)
            {
                string key = $"{id}-{(message.outgoing ? "out" : message.mediaIndex.ToString())}";
                if (!voices.TryGetValue(key, out AudioClip clip))
                {
                    clip = Resources.Load<AudioClip>("Voice/" + key);
                    voices.Add(key, clip);
                }
                Place(Label(frame, "▂ ▄ ▆ ▃ ▇ ▅ ▂ ▅ ▆ ▄ ▂", 27, Gold, TextAnchor.MiddleCenter).rectTransform, .5f, .62f, 285, 58);
                Place(ActionButton(frame, clip == null ? "Запись недоступна" : "▶  Слушать", clip != null ? () =>
                {
                    sound.Stop();
                    sound.clip = clip;
                    sound.Play();
                } : null, Gold, Ink), .5f, .35f, 179, 54);
            }
            else
            {
                string location = message.outgoing ? "player" : id;
                Sprite photo = message.outgoing ? (Art("Scene-player") ?? city) : (Art("Scene-" + id) ?? Portrait(content.FindCharacter(id)));
                AddCover(frame, "Кадр из мира", photo);
                if (message.kind == MessageKind.Video)
                {
                    videoImage = RectNode(frame, "Кадр видео").gameObject.AddComponent<RawImage>();
                    videoImage.raycastTarget = false;
                    videoImage.enabled = false;
                    Fill(videoImage.rectTransform);
                    VideoClip clip = Resources.Load<VideoClip>("Clips/" + location);
                    Bottom(ActionButton(frame, "▶  Смотреть", clip != null ? () => PlayClip(clip) : null, Gold, Ink, 15), 35, 44, 80);
                }
            }

            var caption = Label(card, message.body, 17, TextColor, TextAnchor.MiddleCenter);
            Bottom(caption.rectTransform, 11, 114, 18);
        }

        private void PlayClip(VideoClip clip)
        {
            if (video == null)
            {
                video = gameObject.AddComponent<VideoPlayer>();
                video.playOnAwake = false;
                video.renderMode = VideoRenderMode.RenderTexture;
                video.audioOutputMode = VideoAudioOutputMode.None;
                video.prepareCompleted += prepared =>
                {
                    if (videoImage == null || mediaMessage == null) return;
                    videoImage.enabled = true;
                    prepared.Play();
                };
                video.errorReceived += (_, error) => { if (mediaMessage != null) Toast("Видео не удалось воспроизвести"); Debug.LogWarning(error); };
            }
            video.Stop();
            if (videoFrame == null)
            {
                videoFrame = new RenderTexture(384, 384, 0);
                videoFrame.Create();
            }
            videoImage.texture = videoFrame;
            video.targetTexture = videoFrame;
            video.clip = clip;
            video.Prepare();
        }

        private void StopPlayback()
        {
            sound.Stop();
            if (video != null) video.Stop();
            if (videoImage != null) videoImage.enabled = false;
            videoImage = null;
        }

        private void OnDestroy()
        {
            if (videoFrame == null) return;
            videoFrame.Release();
            Destroy(videoFrame);
        }
    }
}
