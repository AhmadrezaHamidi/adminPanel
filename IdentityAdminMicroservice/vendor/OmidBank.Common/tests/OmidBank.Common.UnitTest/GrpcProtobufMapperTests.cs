using FluentAssertions;
using Google.Protobuf;
using OmidBank.Common.Models.Cryptography;
using OmidBank.Common.Observability.Grpc;
using OmidBank.Common.Observability.Middlewares;
using OmidBank.Common.UnitTest.Protos;

namespace OmidBank.Common.UnitTest;

public sealed class GrpcProtobufMapperTests
{
    [Fact]
    public void Mapper_roundtrips_json_and_envelope()
    {
        var plain = new PlainPayloadMessage { Name = "n", Count = 3 };
        var json = GrpcProtobufMapper.ToJson(plain);
        json.Should().Contain("n");

        var parsed = GrpcProtobufMapper.Parse<PlainPayloadMessage>(json);
        parsed.Name.Should().Be("n");

        var envelope = new EncryptedEnvelopeMessage { EncryptedKey = "k", EncryptedData = "d" };
        GrpcProtobufMapper.TryGetEnvelope(envelope, out var model).Should().BeTrue();
        model.EncryptedKey.Should().Be("k");

        GrpcProtobufMapper.SetEnvelope(envelope, "cipher", "key2");
        envelope.EncryptedData.Should().Be("cipher");

        var log = GrpcProtobufMapper.ToLogBody(new PlainPayloadMessage { Name = new string('x', MiddlewareUtility.MaxBodyLength + 1) });
        log.Should().NotBeNull();

        GrpcProtobufMapper.ToJson(null).Should().BeEmpty();
        var act = () => GrpcProtobufMapper.Parse<PlainPayloadMessage>("not-json");
        act.Should().Throw<Google.Protobuf.InvalidJsonException>();
    }

    [Fact]
    public void CreateMessage_throws_for_non_protobuf()
    {
        var act = () => GrpcProtobufMapper.CreateMessage<string>();
        act.Should().Throw<Exception>();
    }
}
