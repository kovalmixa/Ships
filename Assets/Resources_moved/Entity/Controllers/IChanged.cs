namespace Assets.Entity.Controllers
{
    public interface IChanged
    {
        public bool IsChanged { get; }
        public void MarkChanged();
    }
}
