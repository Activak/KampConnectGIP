namespace KampConnect.Camp.Business.Contracts.ClassTypes;

// Status van een aanvraag via een kampcode (in JSON: "pending", "approved", "rejected")
public enum JoinRequestStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}
