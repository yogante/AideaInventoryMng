namespace AideaInventoryMng.Services
{
    public class UserManagementResult <T>
    {
        public bool Succeeded { get; private set; }
        public T? Value { get; private set; }
        public string? ErrorCode { get; private set; }
        public string? Message { get; private set; }
        public List<string> Errors { get; private set; } = new();


        public static UserManagementResult<T> Success(T value)
        {
            return new UserManagementResult<T>
            {
                Succeeded = true,
                Value = value
            };
        }

        public static UserManagementResult<T> Failure(
            string errorCode,
            string message,
            IEnumerable<string>? errors = null)
        {
            return new UserManagementResult<T>
            {
                Succeeded = false,
                ErrorCode = errorCode,
                Message = message,
                Errors = errors?.ToList() ?? new List<string>()
            };
        }



    }
}
