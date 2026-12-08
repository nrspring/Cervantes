namespace Cervantes.Services.StartNodes.Dto;

/// <summary>A draft's Start card as stored, with the chapter its arrow goes to, if it has one.</summary>
public record StartNodeDto(int DraftId, double CanvasX, double CanvasY, int? ChapterId, int FromAnchor, int ToAnchor);
