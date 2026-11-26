using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    public class CreateTaskRequest : TaskInput
    {
        [EnumDataType(typeof(StatusType))]
        [Description("Where the new task starts: ToDo (default) or Backlog. Other statuses are reached later.")]
        public StatusType Status { get; set; } = StatusType.ToDo;

        public override IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            foreach (var result in base.Validate(validationContext))
                yield return result;

            if (Status is not (StatusType.Backlog or StatusType.ToDo))
                yield return new ValidationResult("A new task must start as Backlog or ToDo.", [nameof(Status)]);
        }
    }
}
