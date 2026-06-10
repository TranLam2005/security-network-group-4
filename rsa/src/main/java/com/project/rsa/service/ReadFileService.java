package com.project.rsa.service;
import org.springframework.web.multipart.MultipartFile;

public interface ReadFileService {
  String readFileContent(MultipartFile file);
}
