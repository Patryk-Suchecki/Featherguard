using System;
using System.Collections.Generic;
using System.Linq;

namespace Featherguard.Meta
{
    public sealed class Workshop
    {
        readonly RecipeBook book;
        readonly MaterialStorage storage;
        readonly IItemStore store;

        public Workshop(RecipeBook book, MaterialStorage storage, IItemStore store, int maxAtOnce)
        {
            this.book = book;
            this.storage = storage;
            this.store = store;
            MaxAtOnce = maxAtOnce;
        }

        public int MaxAtOnce { get; }
        public IReadOnlyList<RecipeDefinition> Recipes => book.All;

        public bool Knows(RecipeDefinition recipe) => book.Knows(recipe);

        public int Owned(RecipeDefinition recipe) => store.Count(recipe.product);

        public int Available(MaterialDefinition material) => storage.Count(material);

        public int MostCraftable(RecipeDefinition recipe)
        {
            if (!book.Knows(recipe) || recipe.product == null) return 0;
            var ingredients = recipe.ingredients.Where(i => i.material != null).ToList();
            int most = ingredients.Count == 0 ? MaxAtOnce : ingredients.Min(i => storage.Count(i.material) / Math.Max(1, i.amount));
            return Math.Min(most, MaxAtOnce);
        }

        public bool CanCraft(RecipeDefinition recipe, int count) => count >= 1 && count <= MostCraftable(recipe);

        public bool Craft(RecipeDefinition recipe, int count)
        {
            if (!CanCraft(recipe, count)) return false;
            foreach (var ingredient in recipe.ingredients.Where(i => i.material != null))
                storage.Remove(ingredient.material, ingredient.amount * count);
            store.Add(recipe.product, count);
            return true;
        }
    }
}
