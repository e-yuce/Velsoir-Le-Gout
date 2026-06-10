namespace Project.ViewModels
{
    public class RatingCommentViewModel
    {
        public string UserName { get; set; } = string.Empty;

        public int MenuRating { get; set; }

        public int CatererRating { get; set; }

        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}