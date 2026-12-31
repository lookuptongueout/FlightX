using System;
using System.Collections.Generic;

namespace DriftFlight.CarX {
    // SHA-256 identities from the original installers, including the pre-GitHub 1.8 build.
    // Store one row per release even when the same pack was reused.
    internal static class ReleaseHistory {
        static readonly Dictionary<string,string> identities=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> modules=new HashSet<string>(StringComparer.Ordinal);
        static void Add(string version,string code,string pack){
            modules.Add("sha256:"+code);
            identities.Add("FlightX.CarX.v"+version+".ksm","sha256:"+code);
            identities.Add("FlightX.v"+version+".assets","sha256:"+pack);
        }
        static ReleaseHistory(){
            Add("1.8", "848712cb9063a71383e5428ef40124bfcd76716bb4add45076171795a207c14d", "b701f9907a9158449f638fec1e05a52356a658259cc067824ed14cbd2d02544b");
            Add("1.8.1", "118b6b1c21a32bd9f1f70b75c2d8beff21f4dd590d446275e6db0ddc5da74c41", "417f42b3269d320f294ecb91eee9f9193de76ed8414e2d12e523ce148d527af6");
            Add("1.8.2", "c27d58cf31204afab69c7da22b23baf32edfa414b66a27e4189329ebb3ef7649", "041b27f3f8a4205962c868e1fc37ab5c565cc03921c3350278d319a0e3d573ba");
            Add("1.8.3", "eac4e64d658a74bfcb7a1e1a800d427a8972835662627282075384c88d85095c", "041b27f3f8a4205962c868e1fc37ab5c565cc03921c3350278d319a0e3d573ba");
            Add("1.8.4", "50b31b3128e8ef47ad0bbe00f3c10e5d1f644d27b291fd12908db8785f1750d4", "a0a5e056f8df88b48e3b5a73368425961087b5dc4702ca8498577c8405a7d23f");
            Add("1.8.5", "dbc4ef896d4b903a8fca5ef84c0a593ef03ed907301ee08e3c4d3ae878666d4f", "76a2dda10dcae69022128a25c0a44ac0d6ead30e962e46c585e14389f37728ad");
            Add("1.8.6", "2e7645315a762a70e7b79daea2a860c3ef3a6e9c709deb65c4cee5dfcbb56d18", "76a2dda10dcae69022128a25c0a44ac0d6ead30e962e46c585e14389f37728ad");
            Add("1.8.7", "502abd00e36c58798ac00fca5730098b5f2aaa60cb1dacfaf01727d9d3d553cf", "76a2dda10dcae69022128a25c0a44ac0d6ead30e962e46c585e14389f37728ad");
            Add("1.8.8", "c2af689692bce022ead8c83f44f0b7b4e66bbfd550e50289cd316be95f6739fc", "76a2dda10dcae69022128a25c0a44ac0d6ead30e962e46c585e14389f37728ad");
            Add("1.8.9", "056193b65ea9cf9cd415848a1ba4c9ce3c16af5b491febed0d686dcf178ec54e", "76a2dda10dcae69022128a25c0a44ac0d6ead30e962e46c585e14389f37728ad");
            Add("1.8.10", "63f1d8ef95ad13674166a60ecc394cdafdae9a151bb5541a8461023b300a55da", "76a2dda10dcae69022128a25c0a44ac0d6ead30e962e46c585e14389f37728ad");
            Add("1.8.11", "c7fd77afca9417c8ea2928a4a0bc4c93c8da5635c28e089d56cba512b8fd525e", "76a2dda10dcae69022128a25c0a44ac0d6ead30e962e46c585e14389f37728ad");
            Add("1.8.12", "c0ec85a39ed52130de8cf24a41a7febe3f4bb3e137ddc9b1680532202eb1f9f0", "76a2dda10dcae69022128a25c0a44ac0d6ead30e962e46c585e14389f37728ad");
            Add("1.8.13", "c1e6774266e63b704d6921e6043e9d9c7a4318e69c2dcee198cceb14f0da247c", "76a2dda10dcae69022128a25c0a44ac0d6ead30e962e46c585e14389f37728ad");
            Add("1.8.14", "bbd8e2bfd5a823a561c9b2018992be2fb03febddd81d37362a117fd08472c65d", "76a2dda10dcae69022128a25c0a44ac0d6ead30e962e46c585e14389f37728ad");
            Add("1.8.15", "eef1883be0f0c31e187d5c64a0b2d935edaf20ff7e817585005d0c850641eb53", "76a2dda10dcae69022128a25c0a44ac0d6ead30e962e46c585e14389f37728ad");
            Add("1.8.16", "0857c40b4be496f6bb57ee9d9f15ec5cda5b828cf039d2ee3584d4527dc2fa3e", "76a2dda10dcae69022128a25c0a44ac0d6ead30e962e46c585e14389f37728ad");
            // Local test installations between public builds.
            Add("1.8.17", "7c706a84f795bda03a708f1b1f9a6a502fd4b4931eb3b299e61731b809470f18", "eddbd420f94a1f46cf49e7f847e395a96e5d0ab74d8ba7bafee2c3e39a43306a");
            Add("1.8.18", "95d822dd7bed1cbad5d94567e790eebbaa663ad221c8c84059826c26f1e1c972", "d21e88bedadb7ad6123d24cda4e3f65bad4ba3d76e628c9120992c6356cb36be");
            Add("1.8.19", "78eb4b8a5572a4d42d40b8e7744eed96faaa408d3757ce2b98c911b353a6010f", "d6b39f3d186a1810792f52aeaae418e556b8e5286ff62c6d4546441b187a3184");
            Add("1.8.20", "3fc504cf93f0b3adff094690c19d436ab72292bb46c53b40cb7130962cffb6e1", "1543b99a87954ab46a301e731d6c20db6a1e7d92173b54477232508b105424e0");
            Add("1.8.21", "71c38b7382df3b28bf3c44d32684f1a4391b29a357f4a72733df2d21352090d0", "12fd97f801a7c67218c539802c19b20e5d01ce4148c36883fb4c586edb584c76");
            Add("1.8.22", "49534e29b6153ed2a35025a671fa6f8cee5cc65a0a42eb76031202a32ad9fd2e", "12fd97f801a7c67218c539802c19b20e5d01ce4148c36883fb4c586edb584c76");
            Add("1.8.23", "25ee10a0b8a20ebd7b898f2be8b7433ef3d2cd171fc3487bc1341f256b4185cc", "a3a18a95ceb394c1b8a83f76527b2672cff5d3853b521355e71d4c5df05e9c78");
            Add("1.8.24", "865bc3c21aded692dbb2d0af1110d603dc441ca77c48b1cc1df1e990b6880ff8", "a3a18a95ceb394c1b8a83f76527b2672cff5d3853b521355e71d4c5df05e9c78");
            Add("1.8.25", "70f4fabdd94dd401fa8e31f4336bd24683cbf839173fab0b97c736079c6b762d", "a3a18a95ceb394c1b8a83f76527b2672cff5d3853b521355e71d4c5df05e9c78");
            Add("1.8.26", "2cf5ae89a0bfe0ae3c1f2ffed66c272507bfe0451655bb1bf69ce93aff2f6ab2", "a3a18a95ceb394c1b8a83f76527b2672cff5d3853b521355e71d4c5df05e9c78");
            Add("1.8.27", "89dfaf8466834bcecbf625bef2155206487643251195315b4f905887e8a0c432", "a3a18a95ceb394c1b8a83f76527b2672cff5d3853b521355e71d4c5df05e9c78");
            Add("1.8.28", "9263db695a531f1bd9bbd562caf07a27e5143ac71dba22e8ca7e05da271c8bfe", "a3a18a95ceb394c1b8a83f76527b2672cff5d3853b521355e71d4c5df05e9c78");
            Add("1.8.29", "0add1cc6f70173e97606a84190aaedfae3ec9ec4fa33e6f015f81642d0939286", "a3a18a95ceb394c1b8a83f76527b2672cff5d3853b521355e71d4c5df05e9c78");
            Add("1.8.30", "fc2021ba2bd82ef1ae2f41a20dbf5294ca6fb9dcd11084344a0397356416b3a3", "a3a18a95ceb394c1b8a83f76527b2672cff5d3853b521355e71d4c5df05e9c78");
            Add("1.8.31", "f08e956dea67c1cd4cdedd58f42b4113390781f808100dbc18866067cdf33dc2", "a3a18a95ceb394c1b8a83f76527b2672cff5d3853b521355e71d4c5df05e9c78");
            Add("1.8.32", "320e85432b69d90c0eb8098c9047fa9a93ca54a6000d2cf52688042540494e7b", "a3a18a95ceb394c1b8a83f76527b2672cff5d3853b521355e71d4c5df05e9c78");
        }
        public static bool KnownName(string name)=>identities.ContainsKey(name);
        public static bool KnownModule(string hash)=>modules.Contains(hash);
        public static bool Matches(string name,string hash)=>
            identities.TryGetValue(name,out string digest)&&digest==hash;
    }
}
