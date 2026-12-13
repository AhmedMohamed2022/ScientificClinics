namespace ScientificClinics.Web.AgoraIO.Common
{
    public interface IPackable
    {
        ByteBuf marshal(ByteBuf outBuf);
    }
}
