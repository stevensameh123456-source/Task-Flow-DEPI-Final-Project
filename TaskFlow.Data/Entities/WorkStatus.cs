namespace TaskFlow.Data.Entities;

/// <summary>The 4 states of a task. (Named WorkStatus to avoid a clash with System.Threading.Tasks.TaskStatus.)</summary>
public enum WorkStatus
{
    ToDo = 0,
    InProgress = 1,
    Review = 2,
    Done = 3
}
