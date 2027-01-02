package com.clinique.medecin.repository;

import com.clinique.medecin.entity.Creneau;
import org.springframework.data.jpa.repository.JpaRepository;

import java.util.List;
import java.util.Optional;

public interface CreneauRepository extends JpaRepository<Creneau, Long> {
    List<Creneau> findByMedecinId(Long medecinId);
    List<Creneau> findByMedecinIdAndDisponibleTrue(Long medecinId);
    Optional<Creneau> findByIdAndMedecinId(Long id, Long medecinId);
}