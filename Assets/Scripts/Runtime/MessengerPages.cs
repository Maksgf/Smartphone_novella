using System.Linq;
using SmartphoneNovella.Data;
using SmartphoneNovella.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace SmartphoneNovella
{
    public sealed partial class FantasyMessengerBootstrap
    {
        private void RenderOnboarding()
        {
            RectTransform list = Scrollable(page, out _, 65);
            if (profileStep == 0)
            {
                Section(list, "ВАША АНКЕТА", "Кто по ту сторону?", "Эту анкету видят героини из других миров.");
                var details = Card(list, 232);
                Top(Label(details, "ИМЯ В ПРИЛОЖЕНИИ", 12, Gold, bold: true).rectTransform, 12, 19, 13, 13);
                Top(Field(details, draftName, "Введите имя", 24, false, value => draftName = value), 36, 49, 13, 13);
                Top(Label(details, "О СЕБЕ", 12, Gold, bold: true).rectTransform, 98, 21, 13, 13);
                Top(Field(details, draftAbout, "Расскажите, что вам интересно в других мирах", 125, true, value => draftAbout = value), 124, 92, 13, 13);
                var emblem = Card(list, 97);
                Top(Label(emblem, "ЗНАК В ПЕРЕПИСКЕ", 12, Gold, bold: true).rectTransform, 6, 22, 13, 13);
                string[] marks = { "✦", "◐", "◇" };
                for (int i = 0; i < marks.Length; i++)
                {
                    string mark = marks[i];
                    var button = ActionButton(emblem, mark, () => { draftEmblem = mark; Render(); },
                        draftEmblem == mark ? GoldDark : Raised, draftEmblem == mark ? Gold : Muted, 25);
                    Column(button, i / 3f, (i + 1) / 3f, 10, 52);
                    button.offsetMin += Vector2.right * 7;
                    button.offsetMax -= Vector2.right * 7;
                }
            }
            else
            {
                Section(list, "ВАША АНКЕТА", "Зачем вы здесь?", "Цель и общие интересы влияют на взаимность.");
                foreach (string intention in StoryRoutes.Intentions)
                {
                    bool picked = draftIntention == intention;
                    Row(ActionButton(list, (picked ? "✓  " : "") + intention, () => { draftIntention = intention; Render(); },
                        picked ? GoldDark : Panel, picked ? Gold : TextColor), 47);
                }

                var tags = Card(list, 210);
                Top(Label(tags, $"ИНТЕРЕСЫ   {draftInterests.Count} / 2", 12, Gold, bold: true).rectTransform, 7, 24, 13, 13);
                for (int i = 0; i < StoryRoutes.Interests.Length; i++)
                {
                    string interest = StoryRoutes.Interests[i];
                    bool picked = draftInterests.Contains(interest);
                    var button = ActionButton(tags, (picked ? "✓  " : "") + interest, () =>
                    {
                        if (picked) draftInterests.Remove(interest);
                        else if (draftInterests.Count < 2) draftInterests.Add(interest);
                        else { Toast("Уберите один интерес, чтобы выбрать другой"); return; }
                        Render();
                    }, picked ? GoldDark : Raised, picked ? Gold : TextColor, 15);
                    int column = i % 2;
                    Column(button, column * .5f, (column + 1) * .5f, 13 + (2 - i / 2) * 51, 43);
                    button.offsetMin += Vector2.right * 8;
                    button.offsetMax -= Vector2.right * 8;
                }
            }

            var next = ActionButton(page, profileStep == 0 ? "Продолжить  ›" : editing ? "Сохранить анкету" : "Войти в приложение", () =>
            {
                if (profileStep == 0) { profileStep = 1; Render(); return; }
                session.SetProfile(draftName, draftAbout, draftIntention, draftInterests, draftEmblem, Time.unscaledTime);
                Save();
                View destination = editing ? View.Profile : View.Discover;
                editing = false;
                Go(destination);
            }, Gold, Ink);
            Bottom(next, 0, 55);
            profileNext = next.GetComponent<Button>();
            ValidateProfile();
        }

        private RectTransform Field(RectTransform parent, string value, string placeholder, int limit, bool multi, System.Action<string> change)
        {
            var field = Box(parent, "Поле анкеты", Ink, rounded);
            field.raycastTarget = true;
            var input = field.gameObject.AddComponent<InputField>();
            input.targetGraphic = field;
            input.lineType = multi ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
            input.characterLimit = limit;
            TextAnchor align = multi ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            var empty = Label(field.rectTransform, placeholder, 16, Muted, align);
            var text = Label(field.rectTransform, "", 17, TextColor, align);
            Fill(empty.rectTransform, 12, 8, 12, 8);
            Fill(text.rectTransform, 12, 8, 12, 8);
            input.placeholder = empty;
            input.textComponent = text;
            input.SetTextWithoutNotify(value);
            input.onValueChanged.AddListener(updated => { change(updated); ValidateProfile(); });
            return field.rectTransform;
        }

        private void ValidateProfile()
        {
            if (profileNext == null) return;
            profileNext.interactable = profileStep == 0 ? draftName.Trim().Length >= 2 :
                draftIntention.Length > 0 && draftInterests.Count > 0;
        }

        private void EditProfile()
        {
            draftName = session.Player.name;
            draftAbout = session.Player.about;
            draftIntention = session.Player.intention;
            draftEmblem = session.Player.portraitId;
            draftInterests = session.Player.interests.ToList();
            editing = true;
            profileStep = 0;
            Go(View.Onboarding);
        }

        private void RenderDiscover()
        {
            var list = Scrollable(page, out _, 64);
            CharacterDefinition[] candidates = session.Discover.ToArray();
            Section(list, candidates.Length > 0 ? $"АНКЕТЫ   {candidates.Length}" : "ЗНАКОМСТВА", "Отклики");
            CharacterDefinition girl = candidates.FirstOrDefault();
            if (girl == null)
            {
                var empty = Card(list, 204);
                Top(Label(empty, "Вы просмотрели все доступные анкеты", 24, TextColor, TextAnchor.MiddleCenter, true).rectTransform, 16, 59, 16, 16);
                Top(Label(empty, "Лайки и переписки ждут в Письмах. Пропущенные анкеты можно посмотреть снова.", 17, Muted, TextAnchor.MiddleCenter).rectTransform, 78, 62, 16, 16);
                Bottom(ActionButton(empty, "Открыть Письма  ›", () => Go(View.Messages), GoldDark, Gold), 12, 46, 13);
                Bottom(ActionButton(page, "Пересмотреть пропущенные анкеты", () =>
                {
                    session.Revisit(Time.unscaledTime);
                    Save();
                    Render();
                    if (!session.Discover.Any()) Toast("Пропущенных анкет пока нет");
                }, Raised, TextColor), 0, 52);
                return;
            }

            Sprite portrait = Portrait(girl);
            bool incomingLike = session.Incoming.Contains(girl.id);
            var card = Card(list, 565);
            card.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var photo = Box(card, "Иллюстрация анкеты", Raised).rectTransform;
            Top(photo, 0, 397);
            photo.gameObject.AddComponent<RectMask2D>();
            AddCover(photo, "Портрет " + girl.displayName, portrait);
            Bottom(Box(photo, "Затемнение портрета", Color.white, fade).rectTransform, 0, 155);
            var badge = Box(photo, "Мир героини", Ink, rounded);
            Place(badge.rectTransform, .25f, .92f, 166, 35);
            Fill(Label(badge.rectTransform, girl.world, 13, Gold, TextAnchor.MiddleCenter, bold: true).rectTransform, 7, 0, 7);
            Bottom(Label(photo, $"{girl.displayName}, {girl.age}", 43, TextColor, serif: true).rectTransform, 38, 63, 18);
            Bottom(Label(photo, $"{girl.species} · {girl.title}", 16, TextColor).rectTransform, 10, 33, 20);

            Top(Label(card, girl.bio, 18, TextColor, TextAnchor.MiddleLeft, true).rectTransform, 404, 67, 17, 15);
            Top(Label(card, string.Join("  ·  ", girl.interests), 14, Muted).rectTransform, 477, 33, 17, 15);
            var route = StoryRoutes.Get(girl.id);
            var shared = route.interests.Where(session.Player.interests.Contains).ToArray();
            string compatibility = incomingLike ? "Она уже поставила вам лайк" : shared.Length > 0 ? "Общее: " + string.Join(", ", shared) :
                session.Player.intention == route.intention ? "У вас совпадает цель" : "Мало общего в анкетах";
            Top(Label(card, compatibility, 14, Gold, bold: true).rectTransform, 519, 33, 17, 15);

            var pass = ActionButton(page, "×  Пропустить", () => { session.Pass(girl.id); Save(); Render(); }, Raised, TextColor);
            Column(pass, 0, .45f, 0, 52);
            var like = ActionButton(page, incomingLike ? "♥  Ответить лайком" : "♥  Поставить лайк", () =>
            {
                if (session.Incoming.Contains(girl.id))
                {
                    request = girl.id;
                    Render();
                    return;
                }
                session.Like(girl.id, Time.unscaledTime);
                Save();
                Render();
                Toast("Лайк отправлен");
            }, Gold, Ink);
            Column(like, .47f, 1, 0, 52);
        }

        private void RenderMessages()
        {
            var list = Scrollable(page, out _);
            Section(list, "КОРРЕСПОНДЕНЦИЯ", "Письма");
            if (session.Incoming.Count > 0)
            {
                var title = Label(list, "ВХОДЯЩИЕ ЛАЙКИ", 12, Gold, bold: true);
                Row(title.rectTransform, 24);
                foreach (string id in session.Incoming)
                {
                    CharacterDefinition girl = content.FindCharacter(id);
                    PersonRow(list, girl, "Поставила вам лайк", "♥", () => { request = id; Render(); }, true);
                }
            }
            if (session.Chats.Count > 0)
            {
                Row(Label(list, "ПЕРЕПИСКИ", 12, Gold, bold: true).rectTransform, 24);
                foreach (ChatState chat in session.Chats)
                {
                    var message = chat.messages.Last();
                    string preview = chat.status != ChatStatus.Idle ? "Ждём ответ…" :
                        message.kind == MessageKind.Text ? message.body : MediaLabel(message.kind);
                    PersonRow(list, content.FindCharacter(chat.girlId), preview, chat.unread ? "●" : "›", () => OpenChat(chat), chat.unread);
                }
            }
            string[] waiting = session.SentLikes.ToArray();
            if (waiting.Length > 0)
            {
                Row(Label(list, "ВАШИ ЛАЙКИ", 12, Gold, bold: true).rectTransform, 24);
                foreach (string id in waiting)
                {
                    var note = Card(list, 65);
                    Top(Label(note, content.FindCharacter(id).displayName, 19, TextColor, serif: true).rectTransform, 4, 28, 12, 12);
                    Top(Label(note, session.IsWaitingForLike(id) ? "Ожидаем ответный лайк…" : "Пока без ответа. Можно обновить анкету.",
                        14, Muted).rectTransform, 34, 24, 12, 12);
                }
            }
            if (session.Chats.Count == 0 && session.Incoming.Count == 0 && waiting.Length == 0)
            {
                var empty = Card(list, 190);
                Top(Label(empty, "Пока писем нет", 29, TextColor, TextAnchor.MiddleCenter, true).rectTransform, 15, 48, 10, 10);
                Top(Label(empty, "Переписка откроется после взаимного лайка.", 17, Muted, TextAnchor.MiddleCenter).rectTransform, 63, 42, 12, 12);
                Bottom(ActionButton(empty, "Смотреть анкеты  ›", () => Go(View.Discover), GoldDark, Gold), 14, 50, 13);
            }
        }

        private void PersonRow(RectTransform parent, CharacterDefinition girl, string detail, string mark, System.Action action, bool highlighted)
        {
            var row = ActionButton(parent, "", action, highlighted ? GoldDark : Panel, TextColor);
            Row(row, 77);
            var avatar = RectNode(row, "Место портрета");
            Edge(avatar, false, 10, 54, 54);
            Avatar(avatar, girl, .5f, .5f, 54);
            Top(Label(row, girl.displayName, 22, TextColor, serif: true).rectTransform, 8, 31, 78, 43);
            Top(Label(row, detail, 14, Muted).rectTransform, 40, 20, 78, 42);
            Edge(Label(row, mark, 19, Gold, TextAnchor.MiddleCenter).rectTransform, true, 8, 32, 36);
        }

        private void RenderProfile()
        {
            var list = Scrollable(page, out _);
            PlayerState player = session.Player;
            Section(list, "ЛИЧНОЕ ДОСЬЕ", player.name);
            var profile = Card(list, 167);
            Top(Label(profile, $"{player.portraitId}  Уровень {player.Level}", 27, TextColor, serif: true).rectTransform, 9, 44, 14, 12);
            Top(Label(profile, $"{player.xp % 30} / 30 опыта до нового уровня", 14, Gold).rectTransform, 54, 24, 16, 14);
            var meter = Box(profile, "Шкала опыта", Line, rounded);
            Top(meter.rectTransform, 83, 7, 16, 16);
            var progress = Box(meter.rectTransform, "Опыт", Gold).rectTransform;
            Fill(progress);
            progress.anchorMax = new Vector2((player.xp % 30) / 30f, 1);
            Bottom(Label(profile, $"♥ {player.likes} лайков     ◇ {player.matches} совпадений     ◌ {player.messagesSent} отправлено",
                15, Muted, TextAnchor.MiddleCenter).rectTransform, 13, 46, 8);
            var bio = Card(list, 148);
            Top(Label(bio, player.intention, 20, TextColor, serif: true).rectTransform, 8, 32, 13, 13);
            Top(Label(bio, player.about.Length > 0 ? player.about : "Описание анкеты пока пустое", 16, Muted).rectTransform, 41, 65, 13, 13);
            Top(Label(bio, string.Join("  ·  ", player.interests), 14, Gold).rectTransform, 109, 26, 13, 13);

            Row(ActionButton(list, $"✦  Навыки  ·  {player.skillPoints} очк.", () => Go(View.Skills), GoldDark, Gold), 57);
            Row(ActionButton(list, "Редактировать анкету", EditProfile, Raised, TextColor), 49);
            Row(ActionButton(list, "Настройки", () => Go(View.Settings), Panel, Muted), 48);
            if (session.Chats.Count > 0)
            {
                Row(Label(list, "ВАШИ СВЯЗИ", 12, Gold, bold: true).rectTransform, 25);
                foreach (ChatState chat in session.Chats)
                    PersonRow(list, content.FindCharacter(chat.girlId), $"Близость {chat.affinity} / 100", "›", () => OpenChat(chat), false);
            }
        }

        private void RenderSkills()
        {
            var list = Scrollable(page, out _);
            Section(list, $"ДОСТУПНО ОЧКОВ   {session.Player.skillPoints}", "Навыки",
                "Навыки открывают особые ответы и способы отправки.");
            foreach (SkillDefinition skill in content.skills)
            {
                int level = session.Skill(skill.id);
                var row = Card(list, 89);
                Top(Label(row, $"{skill.glyph}  {SkillLabels.Name(skill.id)}   {level} / 3", 21, TextColor, serif: true).rectTransform, 9, 35, 14, 70);
                Top(Label(row, SkillLabels.Effect(skill.id), 14, Muted).rectTransform, 44, 39, 15, 69);
                Edge(ActionButton(row, level >= 3 ? "✓" : "+", level < 3 && session.Player.skillPoints > 0 ? () =>
                {
                    if (session.Upgrade(skill.id)) { Save(); Render(); Toast("Навык улучшен"); }
                } : null, GoldDark, Gold, 23), true, 11, 45, 45);
            }
        }

        private void RenderSettings()
        {
            var list = Scrollable(page, out _);
            Section(list, "ПРИЛОЖЕНИЕ", "Настройки");
            Row(ActionButton(list, $"Всплывающие уведомления  ·  {(session.Alerts ? "Вкл" : "Выкл")}", () =>
            {
                session.Alerts = !session.Alerts;
                Save();
                Render();
            }, Panel, TextColor), 57);
            Row(ActionButton(list, $"Звук интерфейса  ·  {(session.Sound ? "Вкл" : "Выкл")}", () =>
            {
                session.Sound = !session.Sound;
                Save();
                Render();
            }, Panel, TextColor), 57);
            Row(ActionButton(list, "Начать новую игру", () => { resetPrompt = true; Render(); }, Panel, PaleRed), 54);
        }
    }
}
