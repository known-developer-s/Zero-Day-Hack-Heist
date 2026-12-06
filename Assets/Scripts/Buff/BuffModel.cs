public abstract class BuffModel
{
    public abstract DurationTrigger DurationTrigger { get; }
   
    public BuffData Data => _data;
    protected BuffData _data;
    
    public bool IsExpired => _duration <= 0;
    protected int _duration;

    public int Stack => _stack;
    public int Duration => _duration;

    protected int _stack;

    public void Initialize(BuffData data)
    {
        _data = data;
    }

    public void StackUp(BuffRequest request)
    {
        _stack += request.stack;

        // 휘발성 버프는 duration이 없음 (트리거 한 번 발동하면 바로 사라짐)
        if (!_data.isVolatile)
        {
            _duration += request.duration;
        }
    }

    public void ReduceDuration()
    {
        _duration--;
    }
}
