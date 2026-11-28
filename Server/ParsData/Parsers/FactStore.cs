using Core.Entities;
using Core.Enums;
using Microsoft.EntityFrameworkCore;
using ParsData.Db;
using ParsData.Infrastructure;

namespace ParsData.Parsers;

public static class FactStore
{
    /// <summary>
    /// Upsert одного факту. verified=false (джерело не відповіло) -> CheckedOn/ReviewAfter НЕ просуваються:
    /// факт чесно "старіє" і "рушій довіри" покаже жовтий/червоний бейдж.
    /// </summary>
    public static void Upsert(ParsDbContext db, Dictionary<string, AirportFactDB> existing, string key, AirportCode airport,
        PassengerStage stage, string sourceKey, string json, bool verified, int reviewDays, DateOnly today, DateOnly seedDate)
    {
        if (existing.TryGetValue(key, out var f))
        {
            if (!Json.Same(f.ValueJson, json)) f.ValueJson = json;
            f.SourceKey = sourceKey; f.AirportCode = airport; f.Stage = stage;
            if (verified) { f.CheckedOn = today; f.ReviewAfter = today.AddDays(reviewDays); }
        }
        else
        {
            var checkedOn = verified ? today : seedDate;
            var row = new AirportFactDB
            {
                Key = key, SourceKey = sourceKey, AirportCode = airport, Stage = stage, ValueJson = json,
                CheckedOn = checkedOn, ReviewAfter = checkedOn.AddDays(reviewDays)
            };
            db.AirportFacts.Add(row);
            existing[key] = row;
        }
    }
}
