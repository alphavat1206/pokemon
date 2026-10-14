using System;
using System.Collections.Generic;

// 소유 여부/등급/도감 순서 정렬을 화면 생성과 분리합니다.
public static class PokemonCollectionModel
{
    public sealed class Entry
    {
        public GachaPokemon Pokemon;
        public int PokedexNumber;
        public int Count;
        public bool IsOwned => Count > 0;
    }

    public static List<Entry> Build(GachaPokemon[] pool, GachaSaveData state)
    {
        if (pool == null || state == null) throw new ArgumentNullException();
        var counts = new Dictionary<string, int>();
        foreach (OwnedGachaPokemon owned in state.owned)
            counts[owned.id] = owned.count;
        var entries = new List<Entry>(pool.Length);
        for (int i = 0; i < pool.Length; i++)
        {
            GachaPokemon pokemon = pool[i];
            counts.TryGetValue(pokemon.id, out int count);
            entries.Add(new Entry { Pokemon = pokemon, PokedexNumber = i + 1, Count = count });
        }
        entries.Sort((a, b) =>
        {
            int ownedOrder = b.IsOwned.CompareTo(a.IsOwned);
            if (ownedOrder != 0) return ownedOrder;
            int gradeOrder = b.Pokemon.grade.CompareTo(a.Pokemon.grade);
            if (gradeOrder != 0) return gradeOrder;
            return a.PokedexNumber.CompareTo(b.PokedexNumber);
        });
        return entries;
    }
}
