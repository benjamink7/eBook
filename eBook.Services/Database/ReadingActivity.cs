namespace eBook.Services.Database;

// Jedan zapis po korisniku, knjizi i danu citanja. Omogucava brojanje citalaca u odabranom periodu
// (LastReadAt se prepisuje pri svakom nastavku citanja, pa za to ne vrijedi).
public class ReadingActivity
{
    public int Id { get; set; }
    public DateTime ReadDate { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
}
