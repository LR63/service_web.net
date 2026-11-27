namespace GameServerApi.Models
{

    public class Item(string name = "", int price = 0, int maxQuantity = 0, int clickValue = 0)
    {
        public int Id { get; init; }
        public string Name { get; set; } = name;
        public int Price { get; set; } = price;
        public int MaxQuantity { get; set; } = maxQuantity;
        public int ClickValue { get; set; } = clickValue;
    }
}
