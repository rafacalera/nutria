using Nutria.Application.Commons.Commands;
using Nutria.Application.DayLogs.Outputs;

namespace Nutria.Application.DayLogs;

public abstract record DayCommand(DateOnly Date, Guid UserId) : Command<DayOutput>(UserId);
