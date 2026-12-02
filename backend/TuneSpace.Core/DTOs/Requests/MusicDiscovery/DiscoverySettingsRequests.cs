using System.ComponentModel.DataAnnotations;

namespace TuneSpace.Core.DTOs.Requests.MusicDiscovery;

public record AdventurousnessRequest([property: Range(0.0, 1.0)] double Adventurousness);

public record LinkLastFmRequest([Required, StringLength(64, MinimumLength = 2)] string Username);
