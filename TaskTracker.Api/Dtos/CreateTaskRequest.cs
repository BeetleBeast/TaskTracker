using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    public class CreateTaskRequest : TaskInput
    {
        /// <summary>Where the task starts: Backlog or ToDo (the default).</summary>
        [EnumDataType(typeof(StatusType))]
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
