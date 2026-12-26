using System.Collections.Generic;
using SmartphoneNovella.Data;

namespace SmartphoneNovella.Runtime
{
    internal static class SkillLabels
    {
        public static string Name(SkillId id) => Names[(int)id];
        public static string Effect(SkillId id) => Effects[(int)id];

        private static readonly string[] Names = { "Флирт", "Переписка", "Эмпатия", "Смелость", "Внимание" };
        private static readonly string[] Effects =
        {
            "Открывает игривые реплики в начале знакомства.",
            "Помогает продолжить обмен голосовыми и рассказать больше.",
            "Каждый новый ранг даёт +1 к близости за отправленное сообщение.",
            "Помогает отправить видеокружок и предложить встречу.",
            "Открывает вопросы о деталях и отправку фотографий."
        };
    }

    public sealed class StoryChoice
    {
        public readonly string line;
        public readonly string answer;
        public readonly MessageKind media;
        public readonly int gain;
        public readonly SkillId? skill;
        public readonly int rank;
        public readonly int affinity;

        public StoryChoice(string line, string answer, int gain = 8, MessageKind media = MessageKind.Text,
            SkillId? skill = null, int rank = 1, int affinity = 0)
        {
            this.line = line;
            this.answer = answer;
            this.gain = gain;
            this.media = media;
            this.skill = skill;
            this.rank = rank;
            this.affinity = affinity;
        }
    }

    public sealed class StoryChapter
    {
        public readonly string prompt;
        public readonly MessageKind incoming;
        public readonly StoryChoice[] choices;

        public StoryChapter(string prompt, MessageKind incoming, params StoryChoice[] choices)
        {
            this.prompt = prompt;
            this.incoming = incoming;
            this.choices = choices;
        }
    }

    public sealed class StoryRoute
    {
        public readonly string intention;
        public readonly string[] interests;
        public readonly string quietEnding;
        public readonly StoryChapter[] chapters;

        public StoryRoute(string intention, string[] interests, string quietEnding, params StoryChapter[] chapters)
        {
            this.intention = intention;
            this.interests = interests;
            this.quietEnding = quietEnding;
            this.chapters = chapters;
        }
    }

    public static class StoryRoutes
    {
        public static readonly string[] Intentions = { "Найти близость", "Увидеть другие миры", "Искать приключения" };
        public static readonly string[] Interests = { "Книги", "Звёзды", "Природа", "Путешествия", "Карты", "Город" };

        public static StoryRoute Get(string id) => Routes.TryGetValue(id, out StoryRoute route) ? route : null;

        private static StoryChapter Intro(string line, string answer, string bold, string reaction, SkillId skill) =>
            new StoryChapter("Первый разговор", MessageKind.Text,
                new StoryChoice(line, answer),
                new StoryChoice(bold, reaction, 14, skill: skill, rank: 2));

        private static StoryChapter Voice(string text, string answer, string voiced, string voicedAnswer) =>
            new StoryChapter("Голос через границу", MessageKind.Voice,
                new StoryChoice(text, answer),
                new StoryChoice(voiced, voicedAnswer, 13, MessageKind.Voice, SkillId.Messaging, 2, 20));

        private static StoryChapter Photo(string text, string answer, string photo, string photoAnswer) =>
            new StoryChapter("Кадр из другого мира", MessageKind.Photo,
                new StoryChoice(text, answer),
                new StoryChoice(photo, photoAnswer, 14, MessageKind.Photo, SkillId.Attention, 2, 28));

        private static StoryChapter Video(string text, string answer, string video, string videoAnswer) =>
            new StoryChapter("На несколько секунд ближе", MessageKind.Video,
                new StoryChoice(text, answer),
                new StoryChoice(video, videoAnswer, 14, MessageKind.Video, SkillId.Confidence, 2, 36));

        private static StoryChapter End(string text, string answer, string date, string dateAnswer) =>
            new StoryChapter("Куда приведёт эта нить?", MessageKind.Text,
                new StoryChoice(text, answer),
                new StoryChoice(date, dateAnswer, 15, skill: SkillId.Confidence, rank: 3, affinity: 53));

        private static readonly Dictionary<string, StoryRoute> Routes = new Dictionary<string, StoryRoute>
        {
            ["miya"] = new StoryRoute(Intentions[0], new[] { "Книги", "Звёзды" },
                "Оставим дверь приоткрытой. Спешить я пока не хочу, но твоё письмо сохраню.",
                Intro("Какую книгу ты сегодня оставила открытой?", "Атлас несуществующих дверей. На полях кто-то рисовал именно моё окно.",
                    "Мне кажется, у твоего архива есть любимая нарушительница правил.", "Любимая? Наконец-то корректное название для моей должности.", SkillId.Flirt),
                Voice("Прочтёшь одну из пометок вслух?", "Слушай. Не открывай дверь, пока не услышишь, как в соседнем мире шуршат страницы.",
                    "Я тоже слышу страницы. Может, наши окна уже рядом?", "Твой голос слышно даже через камень. Тогда послушай, что написано на полях."),
                Photo("Покажешь ту дверь?", "Фотография лестницы за дверью. На нижней ступеньке кто-то оставил горячий лунный чай.",
                    "Вот что видно из моего окна. А что за твоей дверью?", "Свет у тебя тёплый. Держи мой кадр, лестница за дверью ведёт куда-то к тебе."),
                Video("Оставь мне несколько секунд своего архива.", "В кружке свет медленно спускается по ступеням. Где-то рядом Мия перелистывает страницу.",
                    "Отправляю тебе живой сигнал. Дай знать, дошёл ли он.", "Дошёл. Смотри, свет на ступенях мигает в такт твоему сигналу."),
                End("Оставим друг другу записки на полях?", "Договорились. На этот раз я оставлю страницу чистой до твоего ответа.",
                    "Встретимся у двери, когда лицей уснёт?", "После полуночи. Я оставлю чай на первой ступени, а вторую чашку возьму для тебя.")),
            ["liara"] = new StoryRoute(Intentions[0], new[] { "Природа", "Путешествия" },
                "Пусть тропа отдохнёт. Когда снова пойдёт дождь, напиши мне.",
                Intro("Почему после дождя тропы слышнее?", "Капли отмечают безопасные камни. Ошибаешься один раз, потом учишься слушать.",
                    "Тишина у вас добрая или надо сначала заслужить право побыть в ней?", "Сегодня добрая. Мне приятно, что ты спросил прежде, чем войти.", SkillId.Empathy),
                Voice("Запиши мне то, что сейчас слышишь.", "Постой тихо. Слева ручей. Дальше за ручьём птица, которая до сих пор путает рассвет с дождём.",
                    "У нас дождь стучит в стекло. Хочешь сравнить?", "У тебя вода звучит острее. Послушай мой ручей. Может, они найдут общий ритм."),
                Photo("Покажешь место, где можно передохнуть?", "На снимке два камня в папоротнике. Левый всё ещё хранит тепло дневного солнца.",
                    "Вот мой тихий угол. Как выглядит твой?", "У нас тоже есть место для двоих. Смотри, я положила фонарь между камнями."),
                Video("Хотелось бы увидеть, как у вас идёт дождь.", "Свет фонаря дрожит на мокрых листьях. В глубине кадра на мгновение открывается тропа.",
                    "Вот несколько секунд моего дождя. Теперь твоя очередь.", "Я узнала капли по звуку. Смотри, у нас они тоже наконец стихли."),
                End("Буду писать тебе, когда здесь снова пойдёт дождь.", "А я отвечу, если ветер не украдёт сигнал. Сегодня можешь писать даже без дождя.",
                    "Когда ты в следующий раз выйдешь на тропу, возьмёшь меня?", "На рассвете. Надень удобные ботинки. Я уже знаю, где мы будем пить чай.")),
            ["astra"] = new StoryRoute(Intentions[1], new[] { "Звёзды", "Путешествия" },
                "Пока я останусь на своей станции. Но твой сигнал сохраню отдельно.",
                Intro("Куда показывает твой сломанный компас?", "На станцию, которой нет в расписании. И всё же сегодня там горит свет.",
                    "А если компас упрямо показывает на того, с кем тебе по пути?", "Тогда придётся признать, что у меня очень подозрительно хороший компас.", SkillId.Flirt),
                Voice("Ты помнишь голос станции?", "Следующий поезд отправится туда, где вас ждут. Вот так говорило табло. Оно никогда не называло пункт назначения.",
                    "Давай я запишу, как бы прозвучало объявление для тебя.", "Ты произнёс это так, будто действительно готов ждать. Послушай оригинал."),
                Photo("Покажешь пустой перрон?", "Звёзды отражаются в рельсах. В конце платформы горит фонарь, которого вчера не было.",
                    "Мой снимок сделан тоже в ожидании. У тебя есть вид с перрона?", "Да. Знакомое ощущение. Смотри, у меня там тоже горит единственный фонарь."),
                Video("Покажешь, как у вас загорается сигнал?", "Фонари на перроне вспыхивают один за другим. На последних секундах из тумана проступают рельсы.",
                    "Передаю сигнал со своей стороны. Видишь?", "Вижу. Теперь следи за фонарями. Первый уже вспыхнул в ответ."),
                End("Останемся на связи до следующего поезда?", "Да. Сегодня ждать на платформе оказалось неожиданно легко.",
                    "Предлагаю один билет на двоих. Поедем без расписания?", "Попроси два. Мне нравится сидеть у окна, а рядом должно быть твоё собственное место.")),
            ["lera"] = new StoryRoute(Intentions[2], new[] { "Карты", "Город" },
                "Сегодня пойду одна. Но если твоя улица исчезнет с карты, можешь написать.",
                Intro("Что делать, если моего дома вдруг нет на карте?", "Проверь отражение в ближайшей луже. Вейлан иногда забывает, где у него верх.",
                    "На твоей карте больше пропавших улиц или очень смелых картографов?", "Смелых картографов одна. Если подержишь фонарь, нас уже будет двое.", SkillId.Attention),
                Voice("Хочешь рассказать, как найти невидимую улицу?", "Три шага от фонаря. Два от воды. И не смейся. Если засмеёшься, мост перепутает берега.",
                    "Проверка связи. Слышно, где я стою?", "Слышно воду. Значит, ты почти на месте. Записываю, как идти дальше."),
                Photo("Пришли отметку места, где мы не потеряемся.", "На снимке мост и пустая пристань. Лера поставила мелом крест у последнего фонаря.",
                    "Сфотографировал фонарь на своей стороне. Твой похож?", "Похож. Смотри на отражение, там видно, с какой стороны нужно спускаться."),
                Video("Сними, как мост возвращается на карту.", "В воде проступает отражение арки. Через секунду над водой появляется сам мост.",
                    "Посылаю тебе вид с другой стороны. Совпало?", "Почти. У тебя мост уже есть. У меня его пока выдаёт только отражение."),
                End("Давай сверять карты после каждой грозы.", "Согласна. Пришлю тебе карту с пустыми полями. Заполним с обеих сторон.",
                    "Встретимся у последнего фонаря и проверим маршрут ногами?", "Договорились. Если заблудимся, официально объявим это полевой работой."))
        };
    }
}
