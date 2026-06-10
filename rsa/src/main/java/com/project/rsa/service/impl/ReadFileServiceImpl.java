package com.project.rsa.service.impl;

import com.project.rsa.service.ReadFileService;
import org.apache.tika.Tika;
import org.springframework.stereotype.Service;
import org.springframework.web.multipart.MultipartFile;

@Service
public class ReadFileServiceImpl implements ReadFileService {

  private final Tika tika = new Tika();

  @Override
  public String readFileContent(MultipartFile file) {
    try {
      if (file == null || file.isEmpty()) {
        throw new RuntimeException("File không được để trống");
      }

      return tika.parseToString(file.getInputStream());
    } catch (Exception e) {
      throw new RuntimeException("Không thể đọc nội dung file: " + e.getMessage());
    }
  }
}