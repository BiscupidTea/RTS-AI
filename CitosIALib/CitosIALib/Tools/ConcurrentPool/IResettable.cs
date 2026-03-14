namespace CitosIALib.Tools
{
    public interface IResettable
    {
        public void Assign(params object[] parameters);
        public void Reset();
    }
}