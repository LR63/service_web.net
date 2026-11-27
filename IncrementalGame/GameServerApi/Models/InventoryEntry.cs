namespace GameServerApi.Models
{
    public class InventoryEntry(int userId, int itemId, int quantity)
    {
        public int Id { get; init; }
        public required int UserId { get; set; } = userId;
        public required int ItemId { get; set; } = itemId;
        public int Quantity { get; set; } = quantity;
    }
}