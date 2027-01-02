package com.clinique.medecin.repository;

import com.clinique.medecin.entity.Medecin;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.List;
import java.util.Optional;

public interface MedecinRepository extends JpaRepository<Medecin, Long> {

    @Query("SELECT m FROM Medecin m LEFT JOIN FETCH m.creneaux")
    List<Medecin> findAllWithCreneaux();

    @Query("SELECT m FROM Medecin m LEFT JOIN FETCH m.creneaux WHERE m.id = :id")
    Optional<Medecin> findByIdWithCreneaux(@Param("id") Long id);
}