namespace KapSolb.Models.Enums;

// Add new values only at the END (the database stores the number)
public enum RequestStatus { Pending, ReadyForPickup, Claimed, Cancelled, Rejected, NotClaimed }