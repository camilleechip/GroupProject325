using System.Threading.Channels;

namespace GroupProject325.Services;

public class LiveNotifications
{
    private readonly List<Channel<string>> _channels = new();
    private readonly object _lock = new();

    public ChannelReader<string> Subscribe()
    {
        var channel = Channel.CreateUnbounded<string>();

        lock (_lock)
        {
            _channels.Add(channel);
        }

        return channel.Reader;
    }

    public void Unsubscribe(ChannelReader<string> reader)
    {
        lock (_lock)
        {
            var channel = _channels.FirstOrDefault(c => c.Reader == reader);
            if (channel != null)
            {
                _channels.Remove(channel);
                channel.Writer.TryComplete();
            }
        }
    }

    public void Notify(string message)
    {
        lock (_lock)
        {
            foreach (var channel in _channels)
            {
                channel.Writer.TryWrite(message);
            }
        }    
    } 
}