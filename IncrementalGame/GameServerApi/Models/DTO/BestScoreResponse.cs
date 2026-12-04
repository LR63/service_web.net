namespace GameServerApi.Models.DTO
{
    public record BestScoreResponse(int? UserId, int BestScore)
    {
        public int? UserId { get; set; } = UserId;
        public int BestScore { get; set; } = BestScore;
    }
}
