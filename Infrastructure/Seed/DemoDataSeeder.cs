using Messenger.Application.Abstractions;
using Messenger.Data;
using Messenger.Domain;
using Microsoft.EntityFrameworkCore;

namespace Messenger.Infrastructure.Seed;

public static class DemoDataSeeder
{
    private static readonly string[] SampleTexts =
    [
        "Привет!",
        "Как дела?",
        "Скинь, пожалуйста, материалы.",
        "Сегодня встретимся после пары.",
        "Ок, договорились.",
        "Я немного задержусь.",
        "Есть новости по проекту?",
        "Да, всё идёт по плану.",
        "Можешь проверить этот момент?",
        "Спасибо!",
        "Отличная идея.",
        "Давай завтра продолжим.",
        "Нужно обсудить детали.",
        "Я на связи.",
        "Готово, посмотри.",
        "Кажется, тут баг.",
        "Исправил, проверь ещё раз.",
        "Кто свободен вечером?",
        "Пишите в общий чат.",
        "Договорились, делаем так."
    ];

    public static async Task RunAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        Console.WriteLine("Seed: очистка базы...");
        await db.Database.MigrateAsync();
        await db.Database.ExecuteSqlRawAsync("""
            TRUNCATE TABLE
                "MessageDeliveries",
                "Messages",
                "ChatParticipants",
                "Chats",
                "Users"
            RESTART IDENTITY CASCADE;
            """);

        var random = new Random(42);
        var passwordHash = passwordHasher.Hash("password");

        Console.WriteLine("Seed: создание 10 пользователей (пароль: password)...");
        var users = new List<User>();
        for (var i = 1; i <= 10; i++)
        {
            var user = User.Create($"user{i}", passwordHash);
            users.Add(user);
            db.Users.Add(user);
        }

        await db.SaveChangesAsync();

        Console.WriteLine("Seed: личные чаты...");
        await CreatePersonalChatsAsync(db, users, random);

        Console.WriteLine("Seed: групповые чаты...");
        await CreateGroupChatsAsync(db, users, random);

        Console.WriteLine("Seed: сообщения...");
        await CreateMessagesAsync(db, random);

        await PrintSummaryAsync(db);
        Console.WriteLine("Seed: готово.");
    }

    private static async Task CreatePersonalChatsAsync(AppDbContext db, List<User> users, Random random)
    {
        var target = users.ToDictionary(u => u.Id, _ => random.Next(5, 8)); // 5..7
        var current = users.ToDictionary(u => u.Id, _ => 0);
        var pairs = new HashSet<(int, int)>();

        var safety = 0;
        while (users.Any(u => current[u.Id] < target[u.Id]) && safety++ < 5000)
        {
            var needy = users
                .Where(u => current[u.Id] < target[u.Id])
                .OrderBy(u => current[u.Id] - target[u.Id])
                .ToList();

            var a = needy[0];
            var partners = users
                .Where(u => u.Id != a.Id)
                .OrderBy(u => current[u.Id] < target[u.Id] ? 0 : 1)
                .ThenBy(_ => random.Next())
                .ToList();

            var created = false;
            foreach (var b in partners)
            {
                var key = a.Id < b.Id ? (a.Id, b.Id) : (b.Id, a.Id);
                if (!pairs.Add(key))
                    continue;

                var chat = Chat.CreatePersonal(a, b);
                db.Chats.Add(chat);
                current[a.Id]++;
                current[b.Id]++;
                created = true;
                break;
            }

            if (!created)
                break;
        }

        await db.SaveChangesAsync();
    }

    private static async Task CreateGroupChatsAsync(AppDbContext db, List<User> users, Random random)
    {
        var target = users.ToDictionary(u => u.Id, _ => random.Next(2, 5)); // 2..4
        var current = users.ToDictionary(u => u.Id, _ => 0);
        var groupIndex = 1;
        var safety = 0;

        while (users.Any(u => current[u.Id] < target[u.Id]) && safety++ < 200)
        {
            var owner = users
                .Where(u => current[u.Id] < target[u.Id])
                .OrderBy(_ => random.Next())
                .First();

            var chat = Chat.CreateGroup($"Группа {groupIndex++}", owner);
            current[owner.Id]++;

            var memberSlots = random.Next(2, 5);
            var candidates = users
                .Where(u => u.Id != owner.Id)
                .OrderBy(u => current[u.Id] < target[u.Id] ? 0 : 1)
                .ThenBy(_ => random.Next())
                .Take(memberSlots)
                .ToList();

            foreach (var member in candidates)
            {
                var role = random.NextDouble() < 0.2
                    ? ParticipantRole.Reader
                    : ParticipantRole.Writer;

                chat.AddParticipant(member, role, owner);
                current[member.Id]++;
            }

            db.Chats.Add(chat);
        }

        await db.SaveChangesAsync();
    }

    private static async Task CreateMessagesAsync(AppDbContext db, Random random)
    {
        var chats = await db.Chats
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
            .ToListAsync();

        foreach (var chat in chats)
        {
            var writers = chat.Participants
                .Where(p => p.CanWrite())
                .Select(p => p.User)
                .Where(u => u is not null)
                .ToList();

            if (writers.Count == 0)
                continue;

            var count = random.Next(10, 51);
            for (var i = 0; i < count; i++)
            {
                var author = writers[random.Next(writers.Count)];
                var text = SampleTexts[random.Next(SampleTexts.Length)];
                chat.SendMessage(author, text, Guid.NewGuid());
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task PrintSummaryAsync(AppDbContext db)
    {
        var users = await db.Users.AsNoTracking().OrderBy(u => u.Id).ToListAsync();
        var chats = await db.Chats
            .AsNoTracking()
            .Include(c => c.Participants)
            .Include(c => c.Messages)
            .ToListAsync();

        Console.WriteLine($"Пользователей: {users.Count}");
        Console.WriteLine($"Чатов: {chats.Count} (личных: {chats.Count(c => c.Type == ChatType.Personal)}, групп: {chats.Count(c => c.Type == ChatType.Group)})");
        Console.WriteLine($"Сообщений: {chats.Sum(c => c.Messages.Count)}");
        Console.WriteLine();
        Console.WriteLine("Логины: user1..user10, пароль: password");
        Console.WriteLine();

        foreach (var user in users)
        {
            var personal = chats.Count(c =>
                c.Type == ChatType.Personal && c.Participants.Any(p => p.UserId == user.Id));
            var groups = chats.Count(c =>
                c.Type == ChatType.Group && c.Participants.Any(p => p.UserId == user.Id));

            Console.WriteLine($"{user.Login}: личных={personal}, групп={groups}");
        }
    }
}
