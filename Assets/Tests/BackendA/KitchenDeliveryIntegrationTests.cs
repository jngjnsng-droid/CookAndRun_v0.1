using System.Linq;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using NUnit.Framework;

public sealed class KitchenDeliveryIntegrationTests
{
    static PackingState Pack(out PackedBag bag, bool onion = false)
    {
        var kitchen = new KitchenInventoryState(8);
        var layers = new[] { BurgerIngredient.BottomBun, BurgerIngredient.Patty, BurgerIngredient.Cheese,
            BurgerIngredient.Lettuce, BurgerIngredient.Tomato, BurgerIngredient.TopBun };
        kitchen.TryAddBurger(new BurgerRecipe(onion ? layers.Concat(new[] { BurgerIngredient.Onion }) : layers), _ => true);
        kitchen.TryAdd(FoodItem.ColaCan); kitchen.TryAdd(FoodItem.FrenchFries);
        var packing = new PackingState();
        Assert.That(packing.Deposit(kitchen), Is.EqualTo(3));
        Assert.That(packing.TryPack(new[] { 0, 1, 2 }, out bag), Is.True);
        return packing;
    }
    [Test] public void ConvertsActualBagWithIdentityAndIndividualRecipe()
    {
        var packing = Pack(out var source);
        var bag = PackedBagAdapter.Convert(source);
        Assert.That(bag.id, Is.EqualTo(source.Id));
        Assert.That(bag.contents.foods.Sum(f => f.count), Is.EqualTo(3));
        Assert.That(bag.contents.burgers.Single().ingredients.Single(a => a.id == "bun").count, Is.EqualTo(2));
        Assert.That(source.Contents[0].Burger.Layers.Count, Is.EqualTo(6));
        Assert.That(packing.Bags.Count, Is.EqualTo(1));
    }
    [Test] public void ConvertedMealIsIndependentFromOriginal()
    {
        Pack(out var source);
        var copy = PackedBagAdapter.Convert(source);
        copy.contents.foods.Clear(); copy.contents.burgers[0].ingredients.Clear();
        Assert.That(source.Contents.Count, Is.EqualTo(3));
        Assert.That(PackedBagAdapter.Convert(source).contents.burgers[0].ingredients.Count, Is.EqualTo(5));
    }
    [TestCase(false)] [TestCase(true)]
    public void AcceptedDeliveryConsumesOnlySelectedOriginalBagOnce(bool wrong)
    {
        var packing = Pack(out var source, wrong);
        var extra = new KitchenInventoryState(2); extra.TryAdd(FoodItem.FrenchFries);
        packing.Deposit(extra); packing.TryPack(new[] { 0 }, out var other);
        Pack(out var expected);
        var session = new DeliverySession();
        session.AddOrder(new DeliveryOrder { orderId="test", customerId="npc", destinationId="door", expected=PackedBagAdapter.Convert(expected).contents, required=DeliveryAction.Door });
        foreach(var packed in packing.Bags) Assert.That(session.AddBag(PackedBagAdapter.Convert(packed)), Is.True);
        Assert.That(session.TryDeliver("test", source.Id, DeliveryAction.Door, session.Revision, true, out var result, out _), Is.True);
        Assert.That(result.Success, Is.EqualTo(!wrong));
        Assert.That(packing.TransferAccepted(bag => bag.Id == result.BagId), Is.EqualTo(1));
        Assert.That(packing.TransferAccepted(bag => bag.Id == result.BagId), Is.EqualTo(0));
        Assert.That(packing.Bags.Single().Id, Is.EqualTo(other.Id));
        var reopened = new DeliverySession();
        foreach(var packed in packing.Bags) reopened.AddBag(PackedBagAdapter.Convert(packed));
        Assert.That(reopened.ReadBag(source.Id), Is.Null);
        Assert.That(reopened.BagCount, Is.EqualTo(1));
    }
    [Test] public void RejectedDeliveryPreservesOriginalAndSession()
    {
        var packing = Pack(out var source);
        var session = new DeliverySession(); session.AddBag(PackedBagAdapter.Convert(source));
        Assert.That(session.TryDeliver("missing", source.Id, DeliveryAction.Door, session.Revision, true, out _, out _), Is.False);
        Assert.That(session.BagCount, Is.EqualTo(1)); Assert.That(packing.Bags.Count, Is.EqualTo(1));
    }
    [Test] public void DistinguishesAllDrinkVariants()
    {
        var source = new KitchenInventoryState(4);
        foreach(var item in new[] {FoodItem.ColaCan,FoodItem.ColaBottle,FoodItem.ZeroColaCan,FoodItem.ZeroColaBottle}) source.TryAdd(item);
        var packing = new PackingState(); packing.Deposit(source); packing.TryPack(new[] {0,1,2,3}, out var bag);
        Assert.That(PackedBagAdapter.Convert(bag).contents.foods.Select(a=>a.id).Distinct().Count(), Is.EqualTo(4));
    }
    [Test] public void MultipleBurgersPreserveSeparateRecipesAndRepeatedLayers()
    {
        var source = new KitchenInventoryState(2);
        source.TryAddBurger(new BurgerRecipe(new[]{BurgerIngredient.Patty,BurgerIngredient.Patty,BurgerIngredient.TopBun}),_=>true);
        source.TryAddBurger(new BurgerRecipe(new[]{BurgerIngredient.Cheese,BurgerIngredient.BottomBun}),_=>true);
        var packing = new PackingState(); packing.Deposit(source); packing.TryPack(new[]{0,1},out var bag);
        var converted = PackedBagAdapter.Convert(bag);
        Assert.That(converted.contents.burgers.Count, Is.EqualTo(2));
        Assert.That(converted.contents.burgers[0].ingredients.Single(a=>a.id=="patty").count, Is.EqualTo(2));
        Assert.That(converted.contents.burgers[1].ingredients.Any(a=>a.id=="patty"), Is.False);
    }
}
