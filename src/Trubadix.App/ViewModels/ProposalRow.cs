using Trubadix.Core.Scheduling;

namespace Trubadix.App.ViewModels;

public sealed record ProposalRow(OwedProposal Proposal, Chip Piece, string Where);
