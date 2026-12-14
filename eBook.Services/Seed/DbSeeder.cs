using System.Reflection;
using eBook.Model.Constants;
using eBook.Model.Enums;
using eBook.Services.Books;
using eBook.Services.Database;
using eBook.Services.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace eBook.Services.Seed;

public static class DbSeeder
{
    private const string DefaultPassword = "test";
    private const int CharactersPerPage = 1800;

    // Duze knjige se u pocetnim podacima uzimaju do ove granice, da pocetno punjenje baze ostane brzo.
    private const int MaxCharactersPerSeededBook = 300_000;

    private sealed record BookSeed(
        string CoverName, string Title, string Description, int Year,
        BookAccessType Access, string AuthorName, string[] Genres);

    private static readonly BookSeed[] Books =
    [
        new("pride", "Ponos i predrasude", "Roman o Elizabeth Bennet i gospodinu Darcyju, o ponosu, društvenim predrasudama i ljubavi u engleskom društvu 19. stoljeća.", 1813, BookAccessType.Free, "Jane Austen", ["Roman", "Klasici"]),
        new("frankenstein", "Frankenstein", "Mladi naučnik Victor Frankenstein stvara živo biće i suočava se s posljedicama svog eksperimenta.", 1818, BookAccessType.Free, "Mary Shelley", ["Roman", "Znanstvena fantastika", "Horor"]),
        new("dracula", "Drakula", "Grupa prijatelja se suprotstavlja grofu Drakuli, vampiru koji iz Transilvanije dolazi u Englesku.", 1897, BookAccessType.Premium, "Bram Stoker", ["Horor", "Klasici"]),
        new("studyinscarlet", "Studija u grimizu", "Prva priča o Sherlocku Holmesu i doktoru Watsonu, u kojoj istražuju tajanstveno ubistvo u Londonu.", 1887, BookAccessType.Free, "Arthur Conan Doyle", ["Krimi"]),
        new("leagues", "Dvadeset hiljada milja pod morem", "Kapetan Nemo i njegova podmornica Nautilus vode profesora Aronnaxa kroz podmorske dubine svijeta.", 1870, BookAccessType.Premium, "Jules Verne", ["Avantura", "Znanstvena fantastika"]),
        new("crime", "Zločin i kazna", "Siromašni student Raskoljnikov počini ubistvo i bori se s krivicom i savješću.", 1866, BookAccessType.Premium, "Fjodor Dostojevski", ["Roman", "Klasici"]),
        new("metamorphosis", "Preobražaj", "Gregor Samsa se jednog jutra budi pretvoren u golemog kukca, a njegova porodica se mora nositi s tom promjenom.", 1915, BookAccessType.Free, "Franz Kafka", ["Klasici", "Roman"]),
        new("timemachine", "Vremeplov", "Naučnik putuje daleko u budućnost i otkriva društvo podijeljeno na dvije vrste bića.", 1895, BookAccessType.Free, "H. G. Wells", ["Znanstvena fantastika", "Avantura"]),
        new("dorian", "Slika Doriana Graya", "Mladić ostaje vječno mlad dok njegov portret nosi tragove svih njegovih grijeha.", 1890, BookAccessType.Premium, "Oscar Wilde", ["Roman", "Klasici"]),
        new("tomsawyer", "Pustolovine Toma Sawyera", "Dječak Tom doživljava pustolovine na obalama Mississippija zajedno s prijateljem Huckleberryjem Finnom.", 1876, BookAccessType.Free, "Mark Twain", ["Avantura", "Roman"]),
    ];

    public static async Task SeedAsync(ApplicationDbContext db, ILogger logger)
    {
        if (await db.Roles.AnyAsync())
        {
            return;
        }

        var now = DateTime.UtcNow;

        var adminRole = new Role { Name = AppRoles.Admin };
        var userRole = new Role { Name = AppRoles.User };

        var bosnia = new Country { Name = "Bosna i Hercegovina" };
        var croatia = new Country { Name = "Hrvatska" };
        var serbia = new Country { Name = "Srbija" };

        var sarajevo = new City { Name = "Sarajevo", Country = bosnia };
        var mostar = new City { Name = "Mostar", Country = bosnia };
        var cities = new List<City>
        {
            sarajevo, mostar,
            new() { Name = "Tuzla", Country = bosnia },
            new() { Name = "Banja Luka", Country = bosnia },
            new() { Name = "Zagreb", Country = croatia },
            new() { Name = "Split", Country = croatia },
            new() { Name = "Beograd", Country = serbia }
        };

        var genres = new[] { "Roman", "Klasici", "Krimi", "Znanstvena fantastika", "Horor", "Avantura", "Poezija", "Historija" }
            .ToDictionary(name => name, name => new Genre { Name = name });

        var (adminHash, adminSalt) = PasswordHasher.Hash(DefaultPassword);
        var admin = new User
        {
            FirstName = "Admin", LastName = "eBook", Email = "desktop@ebook.ba", Username = "desktop",
            PasswordHash = adminHash, PasswordSalt = adminSalt, City = mostar, CreatedAt = now,
            UserRoles = { new UserRole { Role = adminRole } }
        };

        var (userHash, userSalt) = PasswordHasher.Hash(DefaultPassword);
        var reader = new User
        {
            FirstName = "Korisnik", LastName = "eBook", Email = "mobile@ebook.ba", Username = "mobile",
            PasswordHash = userHash, PasswordSalt = userSalt, City = sarajevo, CreatedAt = now,
            UserRoles = { new UserRole { Role = userRole } }
        };

        var plans = new List<SubscriptionPlan>
        {
            new() { Name = "Mjesečna pretplata", Description = "Neograničen pristup Premium knjigama mjesec dana.", Price = 4.99m, Currency = "eur", DurationInMonths = 1 },
            new() { Name = "Godišnja pretplata", Description = "Neograničen pristup Premium knjigama godinu dana uz povoljniju cijenu.", Price = 49.99m, Currency = "eur", DurationInMonths = 12 }
        };

        var authors = new Dictionary<string, Author>
        {
        ["Jane Austen"] = new Author { FirstName = "Jane", LastName = "Austen" },
        ["Mary Shelley"] = new Author { FirstName = "Mary", LastName = "Shelley" },
        ["Bram Stoker"] = new Author { FirstName = "Bram", LastName = "Stoker" },
        ["Arthur Conan Doyle"] = new Author { FirstName = "Arthur Conan", LastName = "Doyle" },
        ["Jules Verne"] = new Author { FirstName = "Jules", LastName = "Verne" },
        ["Fjodor Dostojevski"] = new Author { FirstName = "Fjodor", LastName = "Dostojevski" },
        ["Franz Kafka"] = new Author { FirstName = "Franz", LastName = "Kafka" },
        ["H. G. Wells"] = new Author { FirstName = "H. G.", LastName = "Wells" },
        ["Oscar Wilde"] = new Author { FirstName = "Oscar", LastName = "Wilde" },
        ["Mark Twain"] = new Author { FirstName = "Mark", LastName = "Twain" },
        };

        var books = Books.Select(seed =>
        {
            var pages = BuildPages(seed.CoverName);

            return new Book
            {
                Title = seed.Title,
                Description = seed.Description,
                PublishedYear = seed.Year,
                AccessType = seed.Access,
                PageCount = pages.Count,
                CoverImage = LoadCover(seed.CoverName),
                CreatedAt = now,
                Author = authors[seed.AuthorName],
                BookGenres = seed.Genres.Select(g => new BookGenre { Genre = genres[g] }).ToList(),
                Pages = pages
            };
        }).ToList();

        // Demonstracijski citaoci s ocjenama, favoritima i napretkom, da preporucivac ima podatke za rad.
        // Korisnik "mobile" namjerno nema interakcija, pa pokazuje preporuke za novog korisnika.
        var demoReaders = new[] { ("Ana", "ana"), ("Emir", "emir"), ("Lejla", "lejla") }
            .Select(entry =>
            {
                var (hash, salt) = PasswordHasher.Hash(DefaultPassword);

                return new User
                {
                    FirstName = entry.Item1, LastName = "Demo", Email = $"{entry.Item2}@ebook.ba", Username = entry.Item2,
                    PasswordHash = hash, PasswordSalt = salt, City = sarajevo, CreatedAt = now,
                    UserRoles = { new UserRole { Role = userRole } }
                };
            })
            .ToDictionary(user => user.Username);

        Book Pick(string coverName) => books[Array.FindIndex(Books, seed => seed.CoverName == coverName)];

        var reviews = new List<Review>();
        var favorites = new List<Favorite>();
        var progresses = new List<ReadingProgress>();
        var activities = new List<ReadingActivity>();

        void Interact(string username, string coverName, int? rating = null, bool favorite = false, bool? finished = null)
        {
            var user = demoReaders[username];
            var book = Pick(coverName);

            if (rating is not null)
            {
                reviews.Add(new Review { User = user, Book = book, Rating = rating.Value, CreatedAt = now });
            }

            if (favorite)
            {
                favorites.Add(new Favorite { User = user, Book = book, CreatedAt = now });
            }

            if (finished is not null)
            {
                progresses.Add(new ReadingProgress
                {
                    User = user, Book = book, IsFinished = finished.Value, LastReadAt = now,
                    FinishedAt = finished.Value ? now : null,
                    CurrentPage = finished.Value ? book.PageCount : Math.Min(3, book.PageCount)
                });
                activities.Add(new ReadingActivity { User = user, Book = book, ReadDate = now.Date });
            }
        }

        Interact("ana", "frankenstein", rating: 5, favorite: true, finished: true);
        Interact("ana", "dracula", rating: 5, favorite: true, finished: false);
        Interact("ana", "pride", rating: 4, finished: true);
        Interact("emir", "studyinscarlet", rating: 5, finished: true);
        Interact("emir", "timemachine", rating: 4, finished: true);
        Interact("emir", "leagues", rating: 5, favorite: true, finished: false);
        Interact("emir", "frankenstein", rating: 4, finished: false);
        Interact("lejla", "pride", rating: 5, favorite: true, finished: true);
        Interact("lejla", "dorian", rating: 5, favorite: true, finished: false);
        Interact("lejla", "crime", rating: 2, finished: false);
        Interact("lejla", "metamorphosis", rating: 4, finished: true);

        var news = new List<News>
        {
            new()
            {
                Title = "Dobrodošli u eBook",
                Content = "Pročitajte besplatne klasike ili odaberite Premium pretplatu za cijelu biblioteku.",
                Image = LoadCover(Books[0].CoverName), CreatedAt = now, CreatedByUser = admin
            },
            new()
            {
                Title = "Nove knjige u katalogu",
                Content = "Katalog je proširen novim klasicima svjetske književnosti. Pogledajte šta je novo.",
                Image = LoadCover(Books[2].CoverName), CreatedAt = now, CreatedByUser = admin
            }
        };

        db.AddRange(adminRole, userRole, bosnia, croatia, serbia);
        db.AddRange(cities);
        db.AddRange(genres.Values);
        db.AddRange(admin, reader);
        db.AddRange(demoReaders.Values);
        db.AddRange(plans);
        db.AddRange(books);
        db.AddRange(reviews);
        db.AddRange(favorites);
        db.AddRange(progresses);
        db.AddRange(activities);
        db.AddRange(news);

        await db.SaveChangesAsync();

        logger.LogInformation("Početni podaci su uspješno upisani u bazu.");
    }

    // Stvarni tekst (javni domen, Project Gutenberg) postoji za dio knjiga; ostale dobijaju jednu stranicu s napomenom.
    private static List<BookPage> BuildPages(string name)
    {
        var text = LoadBookText(name);

        var pages = text is null
            ? new List<string> { "Tekst ove knjige nije uključen u demonstracijske podatke. Administrator ga može dodati putem desktop aplikacije." }
            : BookPaginator.Split(text, CharactersPerPage);

        return pages
            .Select((content, index) => new BookPage { PageNumber = index + 1, Content = content })
            .ToList();
    }

    private static string? LoadBookText(string name)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames()
            .SingleOrDefault(resource => resource.EndsWith($".{name}.txt", StringComparison.OrdinalIgnoreCase));

        if (resourceName is null)
        {
            return null;
        }

        using var reader = new StreamReader(assembly.GetManifestResourceStream(resourceName)!);
        var raw = reader.ReadToEnd().Replace("\r\n", "\n");

        // Uklanja se Gutenberg zaglavlje i podnozje; ostaje samo tekst knjige.
        var start = raw.IndexOf("*** START OF", StringComparison.Ordinal);
        start = start < 0 ? 0 : raw.IndexOf('\n', start) + 1;
        var end = raw.IndexOf("*** END OF", StringComparison.Ordinal);
        var body = raw[start..(end < 0 ? raw.Length : end)];

        // Izvorni fajl ima tvrde prelome redova unutar paragrafa; paragrafi se spajaju u jedan red.
        var paragraphs = body
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(paragraph => paragraph.Replace('\n', ' '));

        var result = new System.Text.StringBuilder();

        foreach (var paragraph in paragraphs)
        {
            if (result.Length + paragraph.Length > MaxCharactersPerSeededBook)
            {
                break;
            }

            result.Append(paragraph).Append("\n\n");
        }

        return result.ToString();
    }

    private static byte[] LoadCover(string coverName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames()
            .Single(name => name.EndsWith($".{coverName}.png", StringComparison.OrdinalIgnoreCase));

        using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);

        return memory.ToArray();
    }
}
