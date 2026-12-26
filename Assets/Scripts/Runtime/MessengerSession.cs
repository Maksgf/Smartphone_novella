using System;
using System.Collections.Generic;
using System.Linq;
using SmartphoneNovella.Data;
using UnityEngine;

namespace SmartphoneNovella.Runtime
{
    public enum ChatStatus { Idle, Waiting, Typing }

    [Serializable]
    public sealed class PlayerState
    {
        public string name = "";
        public string about = "";
        public string portraitId = "✦";
        public string intention = "";
        public List<string> interests = new List<string>();
        public int xp;
        public int skillPoints = 1;
        public int likes;
        public int matches;
        public int messagesSent;
        public int[] skills = { 1, 1, 1, 1, 1 };
        public int Level => xp / 30 + 1;
    }

    [Serializable]
    public sealed class ChatMessage
    {
        public bool outgoing;
        public string body;
        public MessageKind kind;
        public int mediaIndex;
    }

    [Serializable]
    public sealed class ChatState
    {
        public string girlId;
        public List<ChatMessage> messages = new List<ChatMessage>();
        public bool unread;
        public int affinity;
        public int chapter;
        public int pendingChoice = -1;
        [NonSerialized] public ChatStatus status;
        [NonSerialized] public float responseAt;
    }

    public sealed class MessengerSession
    {
        public const int ChapterCount = 5;

        [Serializable]
        private sealed class SaveData
        {
            public PlayerState player = new PlayerState();
            public List<string> liked = new List<string>();
            public List<string> passed = new List<string>();
            public List<string> incoming = new List<string>();
            public List<string> declined = new List<string>();
            public List<ChatState> chats = new List<ChatState>();
            public bool alerts = true;
            public bool sound = true;
        }

        private readonly MessengerContentLibrary content;
        private SaveData state;
        private readonly Dictionary<string, float> signals = new Dictionary<string, float>();

        public PlayerState Player => state.player;
        public IReadOnlyList<ChatState> Chats => state.chats;
        public IReadOnlyList<string> Incoming => state.incoming;
        public IEnumerable<string> SentLikes => state.liked.Where(id => IsAvailable(id) && !state.incoming.Contains(id));
        public bool IsWaitingForLike(string id) => signals.ContainsKey(id);
        public bool LikedByPlayer(string id) => state.liked.Contains(id);
        public bool Alerts { get => state.alerts; set => state.alerts = value; }
        public bool Sound { get => state.sound; set => state.sound = value; }
        public bool HasProfile => !string.IsNullOrWhiteSpace(Player.name);
        public IEnumerable<CharacterDefinition> Discover => content.characters.Where(girl =>
            IsAvailable(girl.id) && !state.liked.Contains(girl.id) && !state.passed.Contains(girl.id));

        public MessengerSession(MessengerContentLibrary content, string json, float now)
        {
            this.content = content;
            try { state = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json); }
            catch (ArgumentException) { state = new SaveData(); }
            state ??= new SaveData();
            foreach (ChatState chat in Chats.Where(chat => chat.pendingChoice >= 0))
            {
                chat.status = ChatStatus.Waiting;
                chat.responseAt = now + .85f;
            }
            ScheduleSignals(now);
        }

        public string Save() => JsonUtility.ToJson(state);

        public void SetProfile(string name, string about, string intention, IEnumerable<string> interests, string emblem, float now)
        {
            Player.name = name.Trim();
            Player.about = about.Trim();
            Player.intention = intention;
            Player.interests = interests.ToList();
            Player.portraitId = emblem;
            foreach (string id in state.incoming.Where(id => !state.liked.Contains(id) && Compatibility(id) < 70).ToArray())
                state.incoming.Remove(id);
            ScheduleSignals(now);
        }

        public int Compatibility(string id)
        {
            StoryRoute route = StoryRoutes.Get(id);
            if (route == null) return 0;
            int common = Player.interests.Count(interest => route.interests.Contains(interest));
            return 25 + common * 20 + (Player.intention == route.intention ? 20 : 0) + (Player.about.Length >= 18 ? 15 : 0);
        }

        public int Skill(SkillId skill) => Player.skills[(int)skill];

        public bool Upgrade(SkillId skill)
        {
            if (Player.skillPoints <= 0 || Skill(skill) >= 3) return false;
            Player.skillPoints--;
            Player.skills[(int)skill]++;
            return true;
        }

        public void Like(string id, float now)
        {
            if (!Discover.Any(girl => girl.id == id) || state.incoming.Contains(id)) return;
            if (state.liked.AddUnique(id))
            {
                Player.likes++;
                GrantXp(3);
            }
            ScheduleSignals(now);
        }

        public void Pass(string id)
        {
            if (Discover.Any(girl => girl.id == id))
            {
                state.passed.AddUnique(id);
                signals.Remove(id);
            }
        }

        public void Revisit(float now)
        {
            state.passed.Clear();
            ScheduleSignals(now);
        }

        public ChatState Accept(string id)
        {
            if (!state.incoming.Remove(id)) return null;
            if (!state.liked.Contains(id))
            {
                state.liked.Add(id);
                Player.likes++;
            }

            var chat = new ChatState { girlId = id, affinity = 8 + Compatibility(id) / 5, unread = true };
            chat.messages.Add(new ChatMessage { body = content.FindCharacter(id).opener });
            state.chats.Insert(0, chat);
            Player.matches++;
            GrantXp(12);
            return chat;
        }

        public void Decline(string id)
        {
            if (state.incoming.Remove(id)) state.declined.AddUnique(id);
        }

        public string LockedReason(ChatState chat, StoryChoice choice)
        {
            var requirement = choice.skill != null && Skill(choice.skill.Value) < choice.rank
                ? $"{SkillLabels.Name(choice.skill.Value)} {choice.rank}"
                : "";
            if (chat.affinity < choice.affinity)
                requirement += (requirement.Length == 0 ? "" : " · ") + $"близость {choice.affinity}";
            return requirement;
        }

        public bool Send(ChatState chat, int index, float now)
        {
            if (chat == null || chat.status != ChatStatus.Idle || chat.chapter >= ChapterCount) return false;
            StoryChoice[] choices = StoryRoutes.Get(chat.girlId).chapters[chat.chapter].choices;
            if (index < 0 || index >= choices.Length) return false;
            StoryChoice choice = choices[index];
            if (LockedReason(chat, choice).Length != 0) return false;
            chat.pendingChoice = index;
            chat.status = ChatStatus.Waiting;
            chat.responseAt = now + 2.15f;
            chat.affinity = Mathf.Clamp(chat.affinity + choice.gain + Skill(SkillId.Empathy) - 1, 0, 100);
            chat.messages.Add(new ChatMessage { outgoing = true, body = choice.line, kind = choice.media, mediaIndex = index });
            Player.messagesSent++;
            GrantXp(15);
            return true;
        }

        public bool Tick(float now, string activeChat, out string latest)
        {
            bool changed = false;
            latest = null;
            foreach (string id in signals.Where(signal => signal.Value <= now).Select(signal => signal.Key).ToArray())
            {
                signals.Remove(id);
                state.incoming.AddUnique(id);
                latest = id;
                changed = true;
            }
            foreach (ChatState chat in Chats)
            {
                if (chat.status == ChatStatus.Idle) continue;
                if (now >= chat.responseAt)
                {
                    StoryRoute story = StoryRoutes.Get(chat.girlId);
                    StoryChapter chapter = story.chapters[chat.chapter];
                    StoryChoice choice = chapter.choices[chat.pendingChoice];
                    string body = choice.answer;
                    MessageKind media = chapter.incoming;
                    if (chat.chapter == ChapterCount - 1 && chat.affinity < 58)
                        body = story.quietEnding;
                    chat.messages.Add(new ChatMessage { body = body, kind = media, mediaIndex = chat.pendingChoice });
                    chat.chapter++;
                    chat.unread = chat.girlId != activeChat;
                    if (chat.unread) latest ??= chat.girlId;
                    chat.status = ChatStatus.Idle;
                    chat.pendingChoice = -1;
                    if (chat.chapter == ChapterCount) GrantXp(16);
                    changed = true;
                }
                else if (chat.status == ChatStatus.Waiting && now >= chat.responseAt - 1.15f)
                {
                    chat.status = ChatStatus.Typing;
                    changed = true;
                }
            }
            return changed;
        }

        private bool IsAvailable(string id) => StoryRoutes.Get(id) != null &&
            !state.declined.Contains(id) && Chats.All(chat => chat.girlId != id);

        private void ScheduleSignals(float now)
        {
            if (!HasProfile) return;
            var previous = new Dictionary<string, float>(signals);
            signals.Clear();
            int offset = 0;
            foreach (CharacterDefinition girl in content.characters)
            {
                if (!IsAvailable(girl.id) || state.passed.Contains(girl.id) || state.incoming.Contains(girl.id)) continue;
                int score = Compatibility(girl.id);
                bool eligible = state.liked.Contains(girl.id) ? score >= 45 : score >= 70;
                if (eligible) signals.Add(girl.id, previous.TryGetValue(girl.id, out float due) ? due : now + 1.8f + offset++ * 1.25f);
            }
        }

        private void GrantXp(int amount)
        {
            int before = Player.Level;
            Player.xp += amount;
            Player.skillPoints += Player.Level - before;
        }
    }

    internal static class UniqueList
    {
        public static bool AddUnique(this List<string> items, string item)
        {
            if (items.Contains(item)) return false;
            items.Add(item);
            return true;
        }
    }
}
