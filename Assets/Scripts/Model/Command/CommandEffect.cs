using UnityEngine;

/// <summary>
/// 전투 커맨드 효과의 베이스 클래스
/// </summary>
public abstract class CommandEffect
{
    /// <summary>
    /// 대상 없는 효과 실행
    /// </summary>
    public virtual void Execute(ProgramModel user)
    {
        
    }

    /// <summary>
    /// 대상 지정 효과 실행
    /// </summary>
    public virtual void Execute(ProgramModel user, ProgramModel target)
    {
        
    }
}