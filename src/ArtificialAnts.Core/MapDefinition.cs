using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArtificialAnts.Core;

public readonly record struct Cell(int X, int Y);
public readonly record struct Supply(Cell Cell, int Quantity);
public readonly record struct Terrain(double Speed, double Energy);

public sealed record MapDefinition(int Version, string Name, int? Seed, ImmutableArray<string> Rows,
    Cell Nest, ImmutableArray<Supply> Food, ImmutableArray<Terrain> Rates)
{
    public const int Size = 40;
    public const string Ground = ".gsmp";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        NumberHandling = JsonNumberHandling.Strict
    };

    [JsonIgnore] public int Width => Rows[0].Length;
    [JsonIgnore] public int Height => Rows.Length;
    [JsonIgnore] public string Hash => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(this, Json)));

    public static MapDefinition Parse(string json)
    {
        var map = JsonSerializer.Deserialize<MapDefinition>(json, Json) ?? throw new JsonException("Mapa vazio.");
        map.Validate();
        return map;
    }

    public void Validate()
    {
        if (Version != 1 || string.IsNullOrWhiteSpace(Name) || Name.Length > 50)
            throw new JsonException("Use a versão 1 e um nome com até 50 caracteres.");
        if (Rows.IsDefaultOrEmpty || Height is < 6 or > 32 || Rows.Any(r => r == null) ||
            Width is < 8 or > 48 || Rows.Any(r => r.Length != Width || r.Any(c => !(Ground + "#~").Contains(c))))
            throw new JsonException("Grade inválida. Use de 8 a 48 colunas e de 6 a 32 linhas com símbolos conhecidos.");
        if (Rates.IsDefaultOrEmpty || Rates.Length != Ground.Length ||
            Rates.Any(r => !(r.Speed is >= 0.1 and <= 3 && r.Energy is >= 0.1 and <= 10)))
            throw new JsonException("Defina cinco terrenos com velocidade de 0,1 a 3 e custo de 0,1 a 10.");
        if (!Open(Nest)) throw new JsonException("O ninho precisa estar em terreno livre.");
        if (Food.IsDefaultOrEmpty || Food.Length > 24)
            throw new JsonException("O mapa deve ter de 1 a 24 fontes de alimento.");
        var occupied = new HashSet<Cell> { Nest };
        foreach (var f in Food)
            if (!Open(f.Cell) || !occupied.Add(f.Cell) || f.Quantity is < 1 or > 999)
                throw new JsonException("Posicione cada fonte em uma célula livre e exclusiva, com 1 a 999 unidades.");
    }

    public bool Open(Cell cell) => cell.X >= 0 && cell.X < Width && cell.Y >= 0 && cell.Y < Height
        && Ground.Contains(Rows[cell.Y][cell.X]);

    public Position Center(Cell c) => new((c.X + .5) * Size, (Height - c.Y - .5) * Size);
    private Cell Locate(Position p) => new((int)Math.Floor(p.X / Size), Height - 1 - (int)Math.Floor(p.Y / Size));
    public Terrain At(Position p)
    {
        var c = Locate(p);
        return Rates[Ground.IndexOf(Rows[c.Y][c.X])];
    }

    // Walk grid crossings in segment order. Diagonal corners need both neighbors free.
    public bool Clear(Position a, Position b)
    {
        var cell = Locate(a);
        var end = Locate(b);
        if (!Open(cell) || !Open(end)) return false;
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var sx = Math.Sign(dx);
        var sy = -Math.Sign(dy);
        while (cell != end)
        {
            var tx = cell.X == end.X ? double.PositiveInfinity :
                ((cell.X + (sx > 0 ? 1 : 0)) * Size - a.X) / dx;
            var ty = cell.Y == end.Y ? double.PositiveInfinity :
                ((Height - cell.Y - (sy > 0 ? 1 : 0)) * Size - a.Y) / dy;
            var stepX = tx <= ty + 1e-12;
            var stepY = ty <= tx + 1e-12;
            if (stepX && !Open(new(cell.X + sx, cell.Y)) ||
                stepY && !Open(new(cell.X, cell.Y + sy))) return false;
            cell = new(cell.X + (stepX ? sx : 0), cell.Y + (stepY ? sy : 0));
            if (!Open(cell)) return false;
        }
        return true;
    }
}
