namespace ReviewPlatform.Domain.Feedback;

public enum FeedbackStatus
{
    New = 1,
    InReview = 2,
    Resolved = 3,
    Archived = 4
}

public enum FeedbackCategory
{
    Service = 1,
    FoodQuality = 2,
    Cleanliness = 3,
    Speed = 4,
    Price = 5,
    Staff = 6,
    Other = 7
}
