using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;

namespace PJDev.DevelopKit.BasicTemplate.Runtime
{
    /// <summary>일반 C# 객체에 사용하는 확장 메서드입니다.</summary>
    public static class ClassExtensions
    {
        /// <summary>
        /// 직렬화 가능한 객체를 복사합니다. 공유 참조와 순환 참조도 유지합니다.
        /// </summary>
        public static T DeepCopy<T>(this T value) where T : class =>
            DeepCopy(value, null);

        /// <summary>멤버의 선언 타입과 실제 타입이 다르면 필요한 실제 타입을 함께 넘깁니다.</summary>
        public static T DeepCopy<T>(this T value, IEnumerable<Type> knownTypes) where T : class
        {
            if (value == null)
                return null;

            Type type = value.GetType();
            if (!Attribute.IsDefined(type, typeof(SerializableAttribute), false)
                && !type.IsArray)
                return null;

            if (value is ISerializable)
                return null;

            var serializer = new DataContractSerializer(type, new DataContractSerializerSettings
            {
                KnownTypes = knownTypes,
                PreserveObjectReferences = true,
                MaxItemsInObjectGraph = int.MaxValue
            });
            using var stream = new MemoryStream();
            serializer.WriteObject(stream, value);
            stream.Position = 0;
            return (T)serializer.ReadObject(stream);
        }
    }
}
