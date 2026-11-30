namespace BlueShift.Feedback
{
    /// <summary>
    /// Regroupe les appliers d'un FeedbackController. Les sorties y déposent leurs contributions.
    /// Un applier est null tant qu'aucune sortie n'en a besoin.
    /// </summary>
    public class FeedbackAppliers
    {
        public TransformApplier Transform;
        public MaterialApplier Material;

        public void BeginFrame()
        {
            Transform?.BeginFrame();
            Material?.BeginFrame();
        }

        public void EndFrame(in FeedbackContext ctx)
        {
            Transform?.EndFrame(ctx);
            Material?.EndFrame(ctx);
        }

        public void Restore()
        {
            Transform?.Restore();
            Material?.Restore();
        }
    }
}
