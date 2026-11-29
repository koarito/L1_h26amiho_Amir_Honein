using System.Diagnostics;
using System.Globalization;

// Omräkningsfaktor från m/s till km/h (formeln kräver km/h)
const double MsToKmh = 3.6;

// Styr huvudloopen: sätts till false när användaren väljer att avsluta
var isRunning = true;

while (isRunning)
{
    // Visa huvudmenyn och läs in ett giltigt val
    var choice = ReadMenuChoice<MainMenuOption>("Huvudmeny - välj ett alternativ:", o => o.ToLabel());

    // Hantera menyvalet
    switch (choice)
    {
        case MainMenuOption.Calculate:
            CalculateMenu();
            break;
        case MainMenuOption.Exit:
            Console.WriteLine("Avslutar....");
            isRunning = false;
            break;
        default:
            // Nås inte i praktiken eftersom ReadMenuChoice bara returnerar giltiga val,
            // men finns kvar som säkerhetsnät om ett nytt menyalternativ läggs till utan case.
            Console.WriteLine("Ogiltig input!");
            break;
    }
}

// Hanterar en hel beräkning: välj enhet, läs in värden, beräkna och skriv ut resultatet
void CalculateMenu()
{
    // Låt användaren välja enhet för vindhastigheten
    var unit = ReadMenuChoice<CalculateMenuOption>("Välj enhet för vindhastigheten:", o => o.ToLabel());

    // Vindhastigheten får inte vara negativ (Math.Pow ger annars NaN)
    double windSpeed = ReadDouble($"Ange vindhastigheten ({unit.ToLabel()}): ", v => v >= 0,
        "Ogiltig input, ange ett tal som är 0 eller större.");
    double temperature = ReadDouble("Ange lufttemperaturen (°C): ");

    // Formeln kräver km/h, så m/s räknas om
    double windSpeedKmh = unit == CalculateMenuOption.M ? windSpeed * MsToKmh : windSpeed;
    
    Debugger.Break();

    // Beräkna WCT
    double wct = CalculateWct(temperature, windSpeedKmh);

    Console.WriteLine();
    ClassifyAndPrintValue(wct);
    Console.WriteLine();
}

// Skriver ut WCT med en decimal och klassificerar värdet
void ClassifyAndPrintValue(double wct)
{
    // Avrunda en gång så att utskriften och klassificeringen alltid stämmer överens
    double rounded = Math.Round(wct, 1);
    Console.WriteLine($"Wind chill-faktorn är {rounded.ToString("F1")} grader.");

    // Villkoren prövas uppifrån och ned, så varje villkor förutsätter att de tidigare var falska
    if (rounded > -25) Console.WriteLine("Kallt");
    else if (rounded >= -35) Console.WriteLine("Mycket kallt");
    else if (rounded >= -60) Console.WriteLine("Risk för frostskada");
    else Console.WriteLine("Stor risk för frostskada");
}

// Beräknar Wind Chill Temperature (WCT) i grader Celsius.
// T = lufttemperatur i °C, V = vindhastighet i km/h
double CalculateWct(double temperature, double windSpeedKmh)
{
    // WCT = 13.12 + 0.6215 * T - 11.37 * V^0.16 + 0.3965 * T * V^0.16
    // V^0.16 används två gånger, så den beräknas bara en gång
    double windFactor = Math.Pow(windSpeedKmh, 0.16);
    return 13.12 + 0.6215 * temperature - 11.37 * windFactor + 0.3965 * temperature * windFactor;
}

// Läser in ett decimaltal och upprepar frågan tills inmatningen är giltig.
// isValid kan användas för extra kontroller, t.ex. att talet inte är negativt.
double ReadDouble(string prompt, Func<double, bool>? isValid = null,
    string errorMessage = "Ogiltig input, ange ett tal.")
{
    while (true)
    {
        Console.Write(prompt);
        var input = Console.ReadLine();

        // Tillåt både "5.5" och "5,5" oavsett datorns språkinställning.
        // TryParse kraschar inte vid felaktig inmatning, den returnerar false.
        // IsFinite stänger ute "NaN" och "Infinity", som TryParse annars godkänner.
        if (input is not null
            && double.TryParse(input.Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out double value)
            && double.IsFinite(value)
            && (isValid?.Invoke(value) ?? true))
        {
            return value;
        }

        Console.WriteLine(errorMessage);
    }
}

// Visar en meny för valfri enum och returnerar ett giltigt val.
// toLabel anger vilken text som visas för varje alternativ.
static T ReadMenuChoice<T>(string title, Func<T, string> toLabel) where T : struct, Enum
{
    while (true)
    {
        Console.WriteLine();
        Console.WriteLine(title);
        foreach (var option in Enum.GetValues<T>())
        {
            Console.WriteLine($"Ange {Convert.ToInt32(option)} för {toLabel(option)}");
        }

        // IsDefined avvisar tal som går att tolka men inte är ett menyval (t.ex. "5")
        if (Enum.TryParse(Console.ReadLine(), out T choice) && Enum.IsDefined(choice))
        {
            return choice;
        }

        Console.WriteLine("Ogiltig input, ange ett definerat menyval.");
    }
}

// Val av enhet för vindhastigheten
internal enum CalculateMenuOption
{
    M = 1,
    Km = 2
}

// Alternativ i huvudmenyn
internal enum MainMenuOption
{
    Calculate = 1,
    Exit = 2
}

// Textetiketter som visas i menyerna
internal static class MenuOptionExtensions
{
    public static string ToLabel(this MainMenuOption mainMenuOption) => mainMenuOption switch
    {
        MainMenuOption.Calculate => "Beräkna Wind chill-faktor",
        MainMenuOption.Exit => "Avsluta",
        _ => throw new ArgumentOutOfRangeException(nameof(mainMenuOption))
    };

    public static string ToLabel(this CalculateMenuOption calculateMenuOption) => calculateMenuOption switch
    {
        CalculateMenuOption.M => "m/s",
        CalculateMenuOption.Km => "km/h",
        _ => throw new ArgumentOutOfRangeException(nameof(calculateMenuOption))
    };
}