using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace AniTrackerG
{
    public class User
    {
        public Guid Id { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
    }

    public class Review
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string AnimeTitle { get; set; }
        public int Score { get; set; }
        public string Status { get; set; }
        public string Content { get; set; }
        public int WatchedEpisodes { get; set; } // Кількість переглянутих серій
        public int TotalEpisodes { get; set; }   // Всього серій в аніме
        public DateTime CreatedAt { get; set; }
    }

    class Program
    {
        static string usersFilePath = "users.json";
        static string reviewsFilePath = "reviews.json";
        static User currentUser = null;

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            while (true)
            {
                Console.Clear();
                Console.WriteLine("=== AniTrackerG ===");

                if (currentUser == null)
                {
                    Console.WriteLine("1. Вхід\n2. Реєстрація\n3. Вихід");
                    Console.Write("Оберіть дію: ");
                    string choice = Console.ReadLine();

                    if (choice == "1") Login();
                    else if (choice == "2") Register();
                    else if (choice == "3") break;
                }
                else
                {
                    Console.WriteLine($"Користувач: {currentUser.Username}");
                    Console.WriteLine("1. Додати аніме та відгук");
                    Console.WriteLine("2. Мій список та прогрес");
                    Console.WriteLine("3. Оновити кількість серій");
                    Console.WriteLine("4. Пошук аніме");
                    Console.WriteLine("5. Вийти");
                    Console.Write("Оберіть дію: ");
                    string choice = Console.ReadLine();

                    if (choice == "1") AddReview();
                    else if (choice == "2") ShowReviews();
                    else if (choice == "3") UpdateProgress();
                    else if (choice == "4") SearchAnime();
                    else if (choice == "5") currentUser = null;
                }
            }
        }

        static void AddReview()
        {
            Console.Clear();
            Console.WriteLine("--- Додавання аніме ---");
            Console.Write("Назва аніме: ");
            string title = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(title))
            {
                Console.WriteLine("Назва не може бути порожньою.");
                Console.ReadKey(); return;
            }

            Console.Write("Всього серій в аніме: ");
            int.TryParse(Console.ReadLine(), out int total);

            Console.Write("Скільки серій вже переглянуто: ");
            int.TryParse(Console.ReadLine(), out int watched);

            if (watched > total)
            {
                Console.WriteLine("Помилка: переглянутих серій не може бути більше, ніж всього.");
                Console.ReadKey(); return;
            }

            Console.Write("Оцінка (0-10): ");
            if (!int.TryParse(Console.ReadLine(), out int score) || score < 0 || score > 10)
            {
                Console.WriteLine("Помилка: оцінка має бути від 0 до 10.");
                Console.ReadKey(); return;
            }

            Console.Write("Статус (Дивлюсь, Завершено, У планах): ");
            string status = Console.ReadLine();

            Console.Write("Текст відгуку: ");
            string content = Console.ReadLine();

            var reviews = LoadData<Review>(reviewsFilePath);
            reviews.Add(new Review
            {
                Id = Guid.NewGuid(),
                UserId = currentUser.Id,
                AnimeTitle = title,
                Score = score,
                Status = status,
                Content = content,
                WatchedEpisodes = watched,
                TotalEpisodes = total,
                CreatedAt = DateTime.Now
            });

            SaveData(reviewsFilePath, reviews);
            Console.WriteLine("Збережено!");
            Console.ReadKey();
        }

        static void ShowReviews()
        {
            Console.Clear();
            var myReviews = LoadData<Review>(reviewsFilePath).Where(r => r.UserId == currentUser.Id).ToList();

            if (!myReviews.Any())
            {
                Console.WriteLine("Список порожній.");
            }
            else
            {
                foreach (var r in myReviews)
                {
                    double percent = r.TotalEpisodes > 0 ? (double)r.WatchedEpisodes / r.TotalEpisodes * 100 : 0;
                    Console.WriteLine($"\n{r.AnimeTitle} | Прогрес: {r.WatchedEpisodes}/{r.TotalEpisodes} ({percent:F0}%)");
                    Console.WriteLine($"Оцінка: {r.Score}/10 | Статус: {r.Status}");
                    Console.WriteLine($"Відгук: {r.Content}");
                    Console.WriteLine(new string('-', 30));
                }
            }
            Console.ReadKey();
        }

        static void UpdateProgress()
        {
            Console.Clear();
            var reviews = LoadData<Review>(reviewsFilePath);
            var myReviews = reviews.Where(r => r.UserId == currentUser.Id).ToList();

            if (!myReviews.Any())
            {
                Console.WriteLine("Немає аніме для оновлення.");
                Console.ReadKey(); return;
            }

            for (int i = 0; i < myReviews.Count; i++)
                Console.WriteLine($"{i + 1}. {myReviews[i].AnimeTitle} (Зараз: {myReviews[i].WatchedEpisodes}/{myReviews[i].TotalEpisodes})");

            Console.Write("\nОберіть номер аніме: ");
            if (int.TryParse(Console.ReadLine(), out int idx) && idx > 0 && idx <= myReviews.Count)
            {
                Console.Write("Нова кількість переглянутих серій: ");
                if (int.TryParse(Console.ReadLine(), out int newWatched) && newWatched <= myReviews[idx - 1].TotalEpisodes)
                {
                    myReviews[idx - 1].WatchedEpisodes = newWatched;
                    SaveData(reviewsFilePath, reviews);
                    Console.WriteLine("Прогрес оновлено!");
                }
                else
                {
                    Console.WriteLine("Помилка у кількості серій.");
                }
            }
            Console.ReadKey();
        }

        static void SearchAnime()
        {
            Console.Clear();
            Console.Write("Введіть назву для пошуку: ");
            string query = Console.ReadLine();
            var results = LoadData<Review>(reviewsFilePath)
                .Where(r => r.UserId == currentUser.Id && r.AnimeTitle.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);

            foreach (var r in results)
                Console.WriteLine($"- {r.AnimeTitle} ({r.WatchedEpisodes}/{r.TotalEpisodes} еп., Оцінка: {r.Score})");

            Console.ReadKey();
        }

        // --- Стандартні методи (Auth, Hash, Save/Load) ---

        static void Register()
        {
            Console.Clear();
            Console.Write("Логін: ");
            string login = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(login) || !login.All(char.IsLetterOrDigit)) return;

            var users = LoadData<User>(usersFilePath);
            if (users.Any(u => u.Username.Equals(login, StringComparison.OrdinalIgnoreCase))) return;

            Console.Write("Пароль: ");
            string password = Console.ReadLine();

            users.Add(new User { Id = Guid.NewGuid(), Username = login, PasswordHash = HashPassword(password) });
            SaveData(usersFilePath, users);
            Console.WriteLine("Успіх!"); Console.ReadKey();
        }

        static void Login()
        {
            Console.Clear();
            Console.Write("Логін: "); string l = Console.ReadLine();
            Console.Write("Пароль: "); string p = HashPassword(Console.ReadLine());
            currentUser = LoadData<User>(usersFilePath).FirstOrDefault(u => u.Username.Equals(l, StringComparison.OrdinalIgnoreCase) && u.PasswordHash == p);
            if (currentUser == null) { Console.WriteLine("Помилка!"); Console.ReadKey(); }
        }

        static string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return string.Concat(bytes.Select(b => b.ToString("x2")));
            }
        }

        static void SaveData<T>(string filePath, List<T> data) => File.WriteAllText(filePath, JsonConvert.SerializeObject(data, Formatting.Indented));
        static List<T> LoadData<T>(string filePath) => File.Exists(filePath) ? JsonConvert.DeserializeObject<List<T>>(File.ReadAllText(filePath)) ?? new List<T>() : new List<T>();
    }
}
