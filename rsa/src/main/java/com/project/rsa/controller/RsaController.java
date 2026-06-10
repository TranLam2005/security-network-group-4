package com.project.rsa.controller;

import com.project.rsa.dto.response.RsaResult;
import com.project.rsa.service.ReadFileService;
import com.project.rsa.service.RsaService;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Controller;
import org.springframework.web.bind.annotation.*;
import org.springframework.web.multipart.MultipartFile;

import java.math.BigInteger;
import java.util.HashMap;
import java.util.Map;

@Controller
@RequiredArgsConstructor
public class RsaController {
    private final RsaService rsaService;
    private final ReadFileService fileReadService;

    @GetMapping("/")
    public String home() {
        return "pages/home";
    }

    @GetMapping("/api/rsa/generate-primes")
    @ResponseBody
    public Map<String, String> generatePrimes(
            @RequestParam(defaultValue = "512") int bits
    ) {
        return rsaService.generatePrimePair(bits);
    }

    @PostMapping("/api/rsa/generate-key")
    @ResponseBody
    public RsaResult generateKey(
            @RequestParam BigInteger p,
            @RequestParam BigInteger q
    ) {
        return rsaService.generateKey(p, q);
    }

    @PostMapping("/api/rsa/sign")
    @ResponseBody
    public Map<String, String> sign(
            @RequestParam String text,
            @RequestParam BigInteger d,
            @RequestParam BigInteger n
    ) {
        return rsaService.sign(text, d, n);
    }

    @PostMapping("/api/rsa/read-file")
    @ResponseBody
    public Map<String, String> readFile(@RequestParam("file") MultipartFile file) {
        String content = fileReadService.readFileContent(file);

        Map<String, String> result = new HashMap<>();
        result.put("content", content);

        return result;
    }

    @PostMapping("/api/rsa/verify")
    @ResponseBody
    public Map<String, Object> verify(
            @RequestParam String text,
            @RequestParam BigInteger signature,
            @RequestParam BigInteger e,
            @RequestParam BigInteger n
    ) {
        boolean valid = rsaService.verify(text, signature, e, n);

        Map<String, Object> result = new HashMap<>();
        result.put("valid", valid);

        return result;
    }
}