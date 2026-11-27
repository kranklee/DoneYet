namespace DoneYet.Client.Models;

public record StampModel(string Kind, int Id, WorkStatus Status, bool CanChange, string ReturnUrl, bool Big = false);

public record AssignmentRowModel(AssignmentDto Item, bool CanChange, string ReturnUrl);
