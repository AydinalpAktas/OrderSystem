namespace OrderSystem.Messaging;

public interface IMessagePublisher
{
    Task PublishAsync<T>(T message) where T : class;
}