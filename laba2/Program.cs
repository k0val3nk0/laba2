using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;


public enum AttackType
{
    Dash,
    GroundSlam,
    Sting,
    Summon
}

public enum CharacterType
{
    Hornet,
    SmallBeetle,
    BigFly,
    SmallFly,
    Beastfly
}

public enum Size
{
    Small,
    Medium,
    Large
}

public enum MovementType
{
    Crawling,
    Flying
}

public struct BattleStats
{
    public int DamageDealt { get; set; }
    public int DamageTaken { get; set; }
    public int AttacksCount { get; set; }

    public BattleStats(int damageDealt, int damageTaken, int attacksCount)
    {
        DamageDealt = damageDealt;
        DamageTaken = damageTaken;
        AttacksCount = attacksCount;
    }

    public override string ToString() =>
        $"Урон: {DamageDealt} получено: {DamageTaken} атаки: {AttacksCount}";
}

public record BattleEvent(string Description, DateTime Timestamp)
{
    public override string ToString() => $"[{Timestamp:HH:mm:ss}] {Description}";
}

public class BattleException : Exception
{
    public BattleException(string message) : base(message) { }
    public override string Message => $"БОЕВАЯ ОШИБКА: {base.Message}";
}

public class InvalidAttackException : BattleException
{
    public InvalidAttackException(string message) : base(message) { }
}

public class StunException : BattleException
{
    public StunException(string message) : base(message) { }
}

public class CharacterDefeatedException : BattleException
{
    public CharacterDefeatedException(string message) : base(message) { }
}


public interface ICombatant
{
    string Name { get; }
    int Health { get; }
    bool IsAlive { get; }
    void TakeDamage(int damage);
    void PerformAttack(ICombatant target);
}


public abstract class Character : ICombatant, IEquatable<Character>, IComparable<Character>
{
    private static int _nextId = 1;

    [JsonInclude]
    public int Id { get; private set; }

    [JsonInclude]
    public string Name { get; protected set; }

    [JsonInclude]
    public int Health { get; protected set; }

    [JsonInclude]
    public int MaxHealth { get; protected set; }

    [JsonInclude]
    public int AttackPower { get; protected set; }

    [JsonInclude]
    public bool IsStunned { get; protected set; }

    [JsonInclude]
    public int StunDuration { get; protected set; }

    [JsonInclude]
    public DateTime CreatedDate { get; private set; }

    [JsonInclude]
    public BattleStats Stats { get; protected set; }

    [JsonInclude]
    public CharacterType Type { get; protected set; }

    public bool IsAlive => Health > 0;

    protected Character(string name, int maxHealth, int attackPower, CharacterType type)
    {
        Id = _nextId++;
        Name = name;
        MaxHealth = maxHealth;
        Health = maxHealth;
        AttackPower = attackPower;
        IsStunned = false;
        StunDuration = 0;
        CreatedDate = DateTime.Now;
        Stats = new BattleStats(0, 0, 0);
        Type = type;
    }

    [JsonConstructor]
    protected Character(int id, string name, int health, int maxHealth, int attackPower,
                       bool isStunned, int stunDuration, DateTime createdDate,
                       BattleStats stats, CharacterType type)
    {
        Id = id;
        Name = name;
        Health = health;
        MaxHealth = maxHealth;
        AttackPower = attackPower;
        IsStunned = isStunned;
        StunDuration = stunDuration;
        CreatedDate = createdDate;
        Stats = stats;
        Type = type;

        if (id >= _nextId) _nextId = id + 1;
    }

    public virtual void TakeDamage(int damage)
    {
        if (!IsAlive)
            throw new InvalidAttackException($"{Name} уже повержен!");

        Health = Math.Max(0, Health - damage);
        Stats = new BattleStats(Stats.DamageDealt, Stats.DamageTaken + damage, Stats.AttacksCount);
    }

    public abstract void PerformAttack(ICombatant target);

    protected void UpdateStats(int damageDealt, int attacksCount)
    {
        Stats = new BattleStats(Stats.DamageDealt + damageDealt, Stats.DamageTaken, Stats.AttacksCount + attacksCount);
    }

    public virtual void ApplyStun(int duration)
    {
        IsStunned = true;
        StunDuration = duration;
    }

    public virtual void UpdateStun()
    {
        if (IsStunned)
        {
            StunDuration--;
            if (StunDuration <= 0)
            {
                IsStunned = false;
            }
        }
    }

    public override bool Equals(object obj) => Equals(obj as Character);
    public bool Equals(Character other) => other != null && Id == other.Id;
    public override int GetHashCode() => Id.GetHashCode();

    public int CompareTo(Character other)
    {
        if (other == null) return 1;
        return AttackPower.CompareTo(other.AttackPower);
    }

    public override string ToString() =>
        $"[{Id}] {Name} ({Type}) HP: {Health}/{MaxHealth} ATK: {AttackPower} " +
        $"{(IsStunned ? "STUNNED" : "READY")} | {Stats}";
}

public class Hornet : Character
{
    [JsonInclude]
    public int ComboCount { get; private set; }

    public Hornet() : base("Хорнет", 100, 15, CharacterType.Hornet)
    {
        ComboCount = 0;
    }

    [JsonConstructor]
    public Hornet(int id, string name, int health, int maxHealth, int attackPower,
                  bool isStunned, int stunDuration, DateTime createdDate,
                  BattleStats stats, CharacterType type, int comboCount)
        : base(id, name, health, maxHealth, attackPower, isStunned, stunDuration, createdDate, stats, type)
    {
        ComboCount = comboCount;
    }

    public override void PerformAttack(ICombatant target)
    {
        if (IsStunned)
            throw new StunException($"{Name} оглушена и не может атаковать!");

        if (!target.IsAlive)
            throw new InvalidAttackException("Нельзя атаковать поверженного противника!");

        ComboCount++;
        int damage = AttackPower + (ComboCount / 3);
        UpdateStats(damage, 1);
        target.TakeDamage(damage);
    }

    public override void ApplyStun(int duration)
    {

    }

    public void ResetCombo() => ComboCount = 0;
}

public abstract class Beetle : Character
{
    [JsonInclude]
    public Size Size { get; protected set; }

    [JsonInclude]
    public MovementType Movement { get; protected set; }

    protected Beetle(string name, Size size, MovementType movement, int health,
                     int attackPower, CharacterType type)
        : base(name, health, attackPower, type)
    {
        Size = size;
        Movement = movement;
    }

    [JsonConstructor]
    protected Beetle(int id, string name, int health, int maxHealth, int attackPower,
                     bool isStunned, int stunDuration, DateTime createdDate,
                     BattleStats stats, CharacterType type, Size size, MovementType movement)
        : base(id, name, health, maxHealth, attackPower, isStunned, stunDuration, createdDate, stats, type)
    {
        Size = size;
        Movement = movement;
    }

    public override string ToString() =>
        $"[{Id}] {Name} ({Type}) {Size} {Movement} | HP: {Health}/{MaxHealth} ATK: {AttackPower}";
}

public class SmallBeetle : Beetle
{
    public SmallBeetle() : base("Малый ползабщий жук", Size.Small, MovementType.Crawling, 10, 5, CharacterType.SmallBeetle) { }

    [JsonConstructor]
    public SmallBeetle(int id, string name, int health, int maxHealth, int attackPower,
                       bool isStunned, int stunDuration, DateTime createdDate,
                       BattleStats stats, CharacterType type, Size size, MovementType movement)
        : base(id, name, health, maxHealth, attackPower, isStunned, stunDuration, createdDate, stats, type, size, movement) { }

    public override void PerformAttack(ICombatant target)
    {
        if (!target.IsAlive)
            throw new InvalidAttackException("Нельзя атаковать поверженного противника!");

        UpdateStats(AttackPower, 1);
        target.TakeDamage(AttackPower);
    }
}

public class BigFly : Beetle
{
    public BigFly() : base("Большой летающий жук", Size.Large, MovementType.Flying, 25, 10, CharacterType.BigFly) { }

    [JsonConstructor]
    public BigFly(int id, string name, int health, int maxHealth, int attackPower,
                  bool isStunned, int stunDuration, DateTime createdDate,
                  BattleStats stats, CharacterType type, Size size, MovementType movement)
        : base(id, name, health, maxHealth, attackPower, isStunned, stunDuration, createdDate, stats, type, size, movement) { }

    public override void PerformAttack(ICombatant target)
    {
        if (!target.IsAlive)
            throw new InvalidAttackException("Нельзя атаковать поверженного противника!");

        UpdateStats(AttackPower, 1);
        target.TakeDamage(AttackPower);
    }
}

public class SmallFly : Beetle
{
    public SmallFly() : base("Маленький летающий жук", Size.Small, MovementType.Flying, 8, 3, CharacterType.SmallFly) { }

    [JsonConstructor]
    public SmallFly(int id, string name, int health, int maxHealth, int attackPower,
                    bool isStunned, int stunDuration, DateTime createdDate,
                    BattleStats stats, CharacterType type, Size size, MovementType movement)
        : base(id, name, health, maxHealth, attackPower, isStunned, stunDuration, createdDate, stats, type, size, movement) { }

    public override void PerformAttack(ICombatant target)
    {
        if (!target.IsAlive)
            throw new InvalidAttackException("Нельзя атаковать поверженного противника!");

        UpdateStats(AttackPower, 1);
        target.TakeDamage(AttackPower);
    }
}

public class Beastfly : Character
{
    private static readonly Random random = new Random();

    [JsonInclude]
    public List<Beetle> SummonedBeetles { get; private set; }

    public Beastfly() : base("ЗВЕРОМУХА", 150, 20, CharacterType.Beastfly)
    {
        SummonedBeetles = new List<Beetle>();
    }

    [JsonConstructor]
    public Beastfly(int id, string name, int health, int maxHealth, int attackPower,
                    bool isStunned, int stunDuration, DateTime createdDate,
                    BattleStats stats, CharacterType type, List<Beetle> summonedBeetles)
        : base(id, name, health, maxHealth, attackPower, isStunned, stunDuration, createdDate, stats, type)
    {
        SummonedBeetles = summonedBeetles ?? new List<Beetle>();
    }

    public override void PerformAttack(ICombatant target)
    {
        if (IsStunned)
            throw new StunException($"{Name} оглушена и не может атаковать!");

        var attackType = (AttackType)random.Next(0, 3);
        int damage = AttackPower;

        switch (attackType)
        {
            case AttackType.Dash:
                damage += 5;
                break;
            case AttackType.GroundSlam:
                damage += 8;
                break;
            case AttackType.Sting:
                damage += 3;
                break;
        }

        UpdateStats(damage, 1);
        target.TakeDamage(damage);
    }

    public void SummonRandomBeetle()
    {
        if (SummonedBeetles.Count >= 3)
            throw new InvalidAttackException("Нельзя призвать больше 3 жуков!");

        var beetleType = random.Next(0, 3);
        Beetle beetle = beetleType switch
        {
            0 => new SmallBeetle(),
            1 => new BigFly(),
            2 => new SmallFly(),
            _ => throw new InvalidOperationException("Неизвестный тип жука")
        };

        SummonedBeetles.Add(beetle);
    }
}

public class CharacterCollection
{
    private LinkedList<Character> _characters;
    private DateTime _initializationDate;

    public string CollectionType => typeof(LinkedList<Character>).FullName;
    public DateTime InitializationDate => _initializationDate;
    public int Count => _characters.Count;

    public CharacterCollection()
    {
        _characters = new LinkedList<Character>();
        _initializationDate = DateTime.Now;
    }

    public void Add(Character character)
    {
        if (character == null)
            throw new ArgumentNullException(nameof(character));

        _characters.AddLast(character);
    }

    public bool Remove(int id)
    {
        var node = _characters.First;
        while (node != null)
        {
            if (node.Value.Id == id)
            {
                _characters.Remove(node);
                return true;
            }
            node = node.Next;
        }
        return false;
    }

    public bool Update(int id, Character newCharacter)
    {
        var node = _characters.First;
        while (node != null)
        {
            if (node.Value.Id == id)
            {
                _characters.Find(node.Value).Value = newCharacter;
                return true;
            }
            node = node.Next;
        }
        return false;
    }

    public void Clear() => _characters.Clear();

    public void Show()
    {
        if (_characters.Count == 0)
        {
            Console.WriteLine("Коллекция пуста");
            return;
        }

        foreach (var character in _characters)
        {
            Console.WriteLine(character);
        }
    }

    public void ReplaceIfLower(Character newCharacter)
    {
        if (newCharacter == null) return;

        var node = _characters.First;
        while (node != null)
        {
            if (node.Value.Name == newCharacter.Name && node.Value.CompareTo(newCharacter) < 0)
            {
                _characters.Find(node.Value).Value = newCharacter;
                Console.WriteLine($"Заменен персонаж: {newCharacter}");
                return;
            }
            node = node.Next;
        }
    }

    public void FilterByType(CharacterType type)
    {
        var filtered = _characters.Where(c => c.Type == type);
        foreach (var character in filtered)
        {
            Console.WriteLine(character);
        }
    }

    public void FilterByHealth(int minHealth)
    {
        var filtered = _characters.Where(c => c.Health >= minHealth);
        foreach (var character in filtered)
        {
            Console.WriteLine(character);
        }
    }

    public void GroupByType()
    {
        var grouped = _characters.GroupBy(c => c.Type)
                                .OrderBy(g => g.Key);

        foreach (var group in grouped)
        {
            Console.WriteLine($"\n=== {group.Key} ===");
            foreach (var character in group)
            {
                Console.WriteLine($"  {character}");
            }
        }
    }

    public void GroupBySize()
    {
        var grouped = _characters
            .Where(c => c is Beetle)
            .Cast<Beetle>()
            .GroupBy(b => b.Size)
            .OrderBy(g => g.Key);

        foreach (var group in grouped)
        {
            Console.WriteLine($"\n=== {group.Key} ===");
            foreach (var character in group)
            {
                Console.WriteLine($"  {character}");
            }
        }
    }

    public void SaveToFile(string filename)
    {
        try
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Converters = { new JsonStringEnumConverter() }
            };

            var data = new CollectionData
            {
                Characters = _characters.ToList(),
                InitializationDate = _initializationDate
            };

            string json = JsonSerializer.Serialize(data, options);
            File.WriteAllText(filename, json);
            Console.WriteLine($"Коллекция сохранена в файл: {filename}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка при сохранении: {ex.Message}");
        }
    }

    public void LoadFromFile(string filename)
    {
        try
        {
            if (!File.Exists(filename))
            {
                Console.WriteLine($"Файл {filename} не существует");
                return;
            }

            string json = File.ReadAllText(filename);
            var options = new JsonSerializerOptions
            {
                Converters = { new JsonStringEnumConverter() }
            };

            var data = JsonSerializer.Deserialize<CollectionData>(json, options);

            if (data != null)
            {
                _characters = new LinkedList<Character>(data.Characters);
                _initializationDate = data.InitializationDate;
                Console.WriteLine($"Коллекция загружена из файла: {filename}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка при загрузке: {ex.Message}");
        }
    }

    private class CollectionData
    {
        public List<Character> Characters { get; set; } = new List<Character>();
        public DateTime InitializationDate { get; set; }
    }
}

public class CommandProcessor
{
    private CharacterCollection _collection;
    private string _currentDataFile;

    public CommandProcessor()
    {
        _collection = new CharacterCollection();
    }

    public void ProcessCommand(string[] args)
    {
        if (args.Length == 0) return;

        try
        {
            switch (args[0].ToLower())
            {
                case "help":
                    ShowHelp();
                    break;
                case "info":
                    ShowInfo();
                    break;
                case "show":
                    _collection.Show();
                    break;
                case "insert":
                    InsertCharacter();
                    break;
                case "update":
                    if (args.Length > 1 && int.TryParse(args[1], out int updateId))
                        UpdateCharacter(updateId);
                    else
                        Console.WriteLine("Использование: update <id>");
                    break;
                case "remove_key":
                    if (args.Length > 1 && int.TryParse(args[1], out int removeId))
                        RemoveCharacter(removeId);
                    else
                        Console.WriteLine("Использование: remove_key <id>");
                    break;
                case "clear":
                    _collection.Clear();
                    Console.WriteLine("Коллекция очищена");
                    break;
                case "save":
                    if (_currentDataFile != null)
                        _collection.SaveToFile(_currentDataFile);
                    else
                        Console.WriteLine("Файл данных не указан. Используйте 'load <filename>' сначала.");
                    break;
                case "load":
                    if (args.Length > 1)
                        LoadCollection(args[1]);
                    else
                        Console.WriteLine("Использование: load <filename>");
                    break;
                case "replace_if_lower":
                    InsertCharacter(true);
                    break;
                case "filter_type":
                    if (args.Length > 1 && Enum.TryParse<CharacterType>(args[1], true, out var filterType))
                        _collection.FilterByType(filterType);
                    else
                        Console.WriteLine("Использование: filter_type <Hornet|SmallBeetle|BigFly|SmallFly|Beastfly>");
                    break;
                case "filter_health":
                    if (args.Length > 1 && int.TryParse(args[1], out int minHealth))
                        _collection.FilterByHealth(minHealth);
                    else
                        Console.WriteLine("Использование: filter_health <min_health>");
                    break;
                case "group_type":
                    _collection.GroupByType();
                    break;
                case "group_size":
                    _collection.GroupBySize();
                    break;
                case "execute":
                    if (args.Length > 1)
                        ExecuteScript(args[1]);
                    else
                        Console.WriteLine("Использование: execute <filename>");
                    break;
                case "exit":
                    Environment.Exit(0);
                    break;

            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка выполнения команды: {ex.Message}");
        }
    }

    private void ShowHelp()
    {
        Console.WriteLine("Доступные команды:");
        Console.WriteLine("  help - показать эту справку");
        Console.WriteLine("  info - информация о коллекции");
        Console.WriteLine("  show - показать все элементы");
        Console.WriteLine("  insert - добавить новый элемент");
        Console.WriteLine("  update <id> - обновить элемент по ID");
        Console.WriteLine("  remove_key <id> - удалить элемент по ID");
        Console.WriteLine("  clear - очистить коллекцию");
        Console.WriteLine("  load <filename> - загрузить коллекцию из файла");
        Console.WriteLine("  save - сохранить коллекцию в файл");
        Console.WriteLine("  replace_if_lower - заменить если слабее");
        Console.WriteLine("  filter_type <type> - фильтр по типу персонажа");
        Console.WriteLine("  filter_health <min> - фильтр по минимальному здоровью");
        Console.WriteLine("  group_type - группировка по типу");
        Console.WriteLine("  group_size - группировка по размеру");
        Console.WriteLine("  execute <filename> - выполнить скрипт");
        Console.WriteLine("  exit - выход из программы");
    }

    private void ShowInfo()
    {
        Console.WriteLine($"Тип коллекции: {_collection.CollectionType}");
        Console.WriteLine($"Дата инициализации: {_collection.InitializationDate}");
        Console.WriteLine($"Количество элементов: {_collection.Count}");
    }

    private void InsertCharacter(bool replaceIfLower = false)
    {
        Console.WriteLine("Выберите тип персонажа:");
        Console.WriteLine("  1 - Hornet");
        Console.WriteLine("  2 - SmallBeetle");
        Console.WriteLine("  3 - BigFly");
        Console.WriteLine("  4 - SmallFly");
        Console.WriteLine("  5 - Beastfly");

        if (!int.TryParse(Console.ReadLine(), out int typeChoice) || typeChoice < 1 || typeChoice > 5)
        {
            Console.WriteLine("Неверный выбор типа");
            return;
        }

        Character character = typeChoice switch
        {
            1 => new Hornet(),
            2 => new SmallBeetle(),
            3 => new BigFly(),
            4 => new SmallFly(),
            5 => new Beastfly(),
            _ => throw new InvalidOperationException("Неизвестный тип")
        };

        if (replaceIfLower)
        {
            _collection.ReplaceIfLower(character);
        }
        else
        {
            _collection.Add(character);
            Console.WriteLine($"Добавлен персонаж: {character}");
        }
    }

    private void UpdateCharacter(int id)
    {
        Console.WriteLine("Создание нового персонажа для замены:");
        InsertCharacter();
        Console.WriteLine("Функция update требует дополнительной реализации для отслеживания созданного персонажа");
    }

    private void RemoveCharacter(int id)
    {
        if (_collection.Remove(id))
            Console.WriteLine($"Персонаж с ID {id} удален");
        else
            Console.WriteLine($"Персонаж с ID {id} не найден");
    }

    private void LoadCollection(string filename)
    {
        _currentDataFile = filename;
        _collection.LoadFromFile(filename);
    }

    private void ExecuteScript(string filename)
    {
        try
        {
            if (!File.Exists(filename))
            {
                Console.WriteLine($"Файл скрипта {filename} не существует");
                return;
            }

            var lines = File.ReadAllLines(filename);
            int lineNumber = 0;

            foreach (var line in lines)
            {
                lineNumber++;
                var trimmedLine = line.Trim();

                if (string.IsNullOrWhiteSpace(trimmedLine) || trimmedLine.StartsWith("#"))
                    continue;

                Console.WriteLine($"[{lineNumber}]> {trimmedLine}");

                try
                {
                    var args = trimmedLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    ProcessCommand(args);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка в строке {lineNumber}: {ex.Message}");
                }

                System.Threading.Thread.Sleep(100);
            }

            Console.WriteLine($"Скрипт {filename} выполнен успешно");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка выполнения скрипта: {ex.Message}");
        }
    }
}

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine();
        Console.WriteLine("Введите 'help' для списка команд");

        var processor = new CommandProcessor();

        if (args.Length > 0)
        {
            processor.ProcessCommand(new[] { "load", args[0] });
        }

        while (true)
        {
            Console.Write("\n> ");
            var input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
                continue;

            var commandArgs = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            processor.ProcessCommand(commandArgs);
        }
    }
}