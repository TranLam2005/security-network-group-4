package com.project.rsa.service.impl;

import com.project.rsa.dto.response.RsaResult;
import com.project.rsa.service.RsaService;
import org.springframework.stereotype.Service;

import java.math.BigInteger;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.SecureRandom;
import java.util.HashMap;
import java.util.Map;

@Service
public class RsaServiceImpl implements RsaService {
    private static final SecureRandom random = new SecureRandom();

    @Override
    public int gcd(int a, int b) {
        while (b != 0) {
            int temp = b;
            b = a % b;
            a = temp;
        }
        return a;
    }

    @Override
    public int findD(int e, int phi) {
        for (int d = 1; d < phi * 10; d++) {
            if ((d * e) % phi == 1) {
                return d;
            }
        }
        throw new IllegalArgumentException("Không tìm được D phù hợp.");
    }

    @Override
    public int findE(int phi) {
        for (int e = 2; e < phi; e++) {
            if (gcd(e, phi) == 1) {
                return e;
            }
        }
        throw new IllegalArgumentException("Không tìm được E phù hợp.");
    }

    @Override
    public boolean isPrime(int number) {
        if (number < 2) {
            return false;
        }

        for (int i = 2; i <= Math.sqrt(number); i++) {
            if (number % i == 0) {
                return false;
            }
        }
        return true;
    }

    @Override
    public RsaResult generateKey(BigInteger p, BigInteger q) {
        validatePrime(p, q);

        BigInteger n = p.multiply(q);

        BigInteger phi = p.subtract(BigInteger.ONE)
                .multiply(q.subtract(BigInteger.ONE));

        BigInteger e = BigInteger.valueOf(65537);

        if (!e.gcd(phi).equals(BigInteger.ONE)) {
            throw new RuntimeException("E không nguyên tố cùng nhau với phi(n)");
        }

        BigInteger d = e.modInverse(phi);

        return new RsaResult(
                e.toString(),
                d.toString(),
                n.toString()
        );
    }

    @Override
    public Map<String, String> generatePrimePair(int bits) {
        if (bits < 256) {
            throw new RuntimeException("Độ dài số nguyên tố tối thiểu là 256 bit");
        }

        BigInteger p;
        BigInteger q;

        do {
            p = BigInteger.probablePrime(bits, random);
            q = BigInteger.probablePrime(bits, random);
        } while (p.equals(q));

        Map<String, String> result = new HashMap<>();
        result.put("p", p.toString());
        result.put("q", q.toString());

        return result;
    }

    private void validatePrime(BigInteger p, BigInteger q) {
        if (p == null || q == null) {
            throw new RuntimeException("P và Q không được để trống");
        }

        if (!p.isProbablePrime(50)) {
            throw new RuntimeException("P phải là số nguyên tố");
        }

        if (!q.isProbablePrime(50)) {
            throw new RuntimeException("Q phải là số nguyên tố");
        }

        if (p.equals(q)) {
            throw new RuntimeException("P và Q không được giống nhau");
        }

        if (p.bitLength() < 256 || q.bitLength() < 256) {
            throw new RuntimeException("P và Q phải là số nguyên tố lớn, tối thiểu 256 bit");
        }
    }

    @Override
    public Map<String, String> sign(String text, BigInteger d, BigInteger n) {
        if (text == null || text.trim().isEmpty()) {
            throw new RuntimeException("Văn bản cần ký không được để trống");
        }

        if (d == null || n == null) {
            throw new RuntimeException("Khóa bí mật không hợp lệ");
        }

        byte[] hashBytes = sha256Bytes(text);

        String hashHex = bytesToHex(hashBytes);

        BigInteger hashNumber = new BigInteger(1, hashBytes);

        BigInteger signature = hashNumber.modPow(d, n);

        Map<String, String> result = new HashMap<>();
        result.put("hash", hashHex);
        result.put("signature", signature.toString());

        return result;
    }

    @Override
    public boolean verify(String text, BigInteger signature, BigInteger e, BigInteger n) {
        if (text == null || text.trim().isEmpty()) {
            throw new RuntimeException("Văn bản cần xác nhận không được để trống");
        }

        if (signature == null || e == null || n == null) {
            throw new RuntimeException("Chữ ký hoặc khóa công khai không hợp lệ");
        }

        byte[] hashBytes = sha256Bytes(text);

        BigInteger originalHashNumber = new BigInteger(1, hashBytes);

        BigInteger decryptedHashNumber = signature.modPow(e, n);

        return originalHashNumber.equals(decryptedHashNumber);
    }

    private byte[] sha256Bytes(String text) {
        try {
            MessageDigest digest = MessageDigest.getInstance("SHA-256");
            return digest.digest(text.getBytes(StandardCharsets.UTF_8));
        } catch (Exception e) {
            throw new RuntimeException("Không thể băm văn bản", e);
        }
    }

    private String bytesToHex(byte[] bytes) {
        StringBuilder hex = new StringBuilder();

        for (byte b : bytes) {
            hex.append(String.format("%02x", b));
        }

        return hex.toString();
    }
}
