using ScannerSimulator;

using var sender = new EventSender();

var scenario = new TestScenario();
var automatic = new AutomaticSimulator();
var history = new HistoryScenario();
var performance = new PerformanceScenario();

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1. Siųsti 30 įėjimų ir 5 išėjimus");
    Console.WriteLine("2. Automatinis generavimas");
    Console.WriteLine("3. Generuoti savaitės istoriją");
    Console.WriteLine("4. Pakartoti testinio scenarijaus įvykį");
    Console.WriteLine("5. Našumo bandymas (1000 įvykių)");
    Console.WriteLine("0. Baigti");
    Console.Write("Pasirinkimas: ");

    var choice = Console.ReadLine();

    if (choice == "0")
    {
        break;
    }
    else if (choice == "1")
    {
        scenario.Run(sender);
    }
    else if (choice == "2")
    {
        var club = ChooseClub();

        if (club is not null)
        {
            automatic.Run(sender, club.Value.CompanyId, club.Value.ClubId);
        }
    }
    else if (choice == "3")
    {
        var club = ChooseClub();

        if (club is not null)
        {
            history.Run(sender, club.Value.CompanyId, club.Value.ClubId);
        }
    }
    else if (choice == "4")
    {
        scenario.RepeatEvent(sender);
    }
    else if (choice == "5")
    {
        await performance.RunAsync(sender);
    }
    else
    {
        Console.WriteLine("Tokio pasirinkimo nėra.");
    }
}

static (string CompanyId, string ClubId)? ChooseClub()
{
    Console.WriteLine("1. Centro klubas");
    Console.WriteLine("2. Parko klubas");
    Console.WriteLine("3. Šiaurės klubas");
    Console.WriteLine("0. Grįžti į meniu");
    Console.Write("Pasirinkite klubą: ");

    var clubChoice = Console.ReadLine();

    if (clubChoice == "1")
    { 
        return ("I001", "K001");
    }
    if (clubChoice == "2")
    {
        return ("I001", "K002");
    }
    if (clubChoice == "3") 
    { 
        return ("I002", "K003");
    }
    if (clubChoice != "0")
    {
        Console.WriteLine("Tokio klubo nėra.");
    }

    return null;
}